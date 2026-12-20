using System;
using System.Collections.Generic;
using System.Threading;
using ForgeCore;
#if FORGECORE_EXTERNAL
using ChunkWriter = ForgeReplay.CompatChunks.ChunkWriter;
#endif

namespace ForgeReplay;

internal sealed class BlockPipeline : IDisposable
{
	private sealed class Job
	{
		internal byte[] Buffer = Array.Empty<byte>();

		internal int Length;

		internal uint StartMs;

		internal uint EndMs;

		internal ushort Type;
	}

	private readonly ChunkWriter _writer;

	private readonly Action<string> _error;

	private readonly uint _blockMs;

	private readonly uint _keyframeMs;

	private readonly Action<BlockPipeline, uint> _fullState;

	private readonly SampleEncoder _encoder = new SampleEncoder();

	private readonly Stack<byte[]> _free = new Stack<byte[]>();

	private readonly Queue<Job> _queue = new Queue<Job>();

	private readonly Thread _thread;

	private readonly object _gate = new object();

	private byte[] _current;

	private uint _blockStart;

	private uint _lastKeyframe;

	private bool _currentIsKeyframe;

	private bool _keyframeNext;

	private bool _finishing;

	private volatile bool _failed;

	private readonly int _buffers;

	private int _lostSamples;

	private int _lostEvents;

	private int _maxQueue;

	internal bool Failed => _failed;

	internal int LostSamples => _lostSamples;

	internal int LostEvents => _lostEvents;

	internal int MaxQueue
	{
		get
		{
			lock (_gate)
			{
				return _maxQueue;
			}
		}
	}

	internal BlockPipeline(ChunkWriter writer, Action<string> error, Action<BlockPipeline, uint> fullState, uint startMs, int buffers = 4, int bufferBytes = 524288, uint blockMs = 2000u, uint keyframeMs = 30000u)
	{
		_writer = writer;
		_error = error;
		_fullState = fullState;
		_blockMs = blockMs;
		_keyframeMs = keyframeMs;
		_buffers = buffers;
		for (int i = 1; i < _buffers; i++)
		{
			_free.Push(new byte[bufferBytes]);
		}
		_current = new byte[bufferBytes];
		_thread = new Thread(Run)
		{
			IsBackground = true,
			Name = "ForgeReplay writer"
		};
		BeginBlock(startMs, keyframe: true);
		_thread.Start();
	}

	internal bool Sample(uint timeMs, int entity, float x, float y, float z, float qx, float qy, float qz, float qw, byte state)
	{
		if (Failed)
		{
			return false;
		}
		if (_encoder.Sample(timeMs, entity, x, y, z, qx, qy, qz, qw, state))
		{
			return true;
		}
		if (_lostSamples++ == 0)
		{
			_error("The block buffer is full; samples are being dropped until the writer catches up.");
		}
		return false;
	}

	internal bool Event(uint timeMs, ushort type, ReadOnlySpan<byte> payload)
	{
		if (Failed)
		{
			return false;
		}
		if (_encoder.Event(timeMs, type, payload))
		{
			return true;
		}
		if (_lostEvents++ == 0)
		{
			_error("The block buffer is full; an event was lost.");
		}
		return false;
	}

	internal void Forget(int entity)
	{
		_encoder.Forget(entity);
	}

	internal void KeyframeNext()
	{
		_keyframeNext = true;
	}

	internal void Tick(uint nowMs)
	{
		if (Failed || (!_keyframeNext && nowMs - _blockStart < _blockMs))
		{
			return;
		}
		byte[] array = null;
		lock (_gate)
		{
			if (_free.Count > 0)
			{
				array = _free.Pop();
			}
		}
		if (array != null)
		{
			byte[] current = _current;
			_current = array;
			Close(current, nowMs);
			BeginBlock(nowMs, _keyframeNext || nowMs - _lastKeyframe >= _keyframeMs);
			_keyframeNext = false;
		}
	}

	internal void Finish(uint nowMs, byte[]? footer = null)
	{
		if (!Failed)
		{
			Close(_current, nowMs);
		}
		Drain();
		if (Failed)
		{
			return;
		}
		try
		{
			if (footer != null)
			{
				_writer.Append(3, nowMs, nowMs, footer);
			}
			_writer.Finish();
		}
		catch (Exception ex)
		{
			Fail("Finishing the recording failed: " + ex.Message);
		}
	}

	public void Dispose()
	{
		Drain();
	}

	private void Drain()
	{
		lock (_gate)
		{
			if (_finishing)
			{
				return;
			}
			_finishing = true;
			Monitor.PulseAll(_gate);
		}
		_thread.Join();
	}

	private void BeginBlock(uint startMs, bool keyframe)
	{
		_blockStart = startMs;
		_currentIsKeyframe = keyframe;
		if (keyframe)
		{
			_lastKeyframe = startMs;
		}
		_encoder.Begin(_current, startMs, keyframe);
		if (keyframe)
		{
			_fullState(this, startMs);
		}
	}

	private void Close(byte[] buffer, uint endMs)
	{
		Job item = new Job
		{
			Buffer = buffer,
			Length = _encoder.Length,
			StartMs = _blockStart,
			EndMs = endMs,
			Type = (ushort)((!_currentIsKeyframe) ? 1 : 2)
		};
		lock (_gate)
		{
			_queue.Enqueue(item);
			if (_queue.Count > _maxQueue)
			{
				_maxQueue = _queue.Count;
			}
			Monitor.PulseAll(_gate);
		}
	}

	private void Run()
	{
		while (true)
		{
			Job job;
			lock (_gate)
			{
				while (_queue.Count == 0)
				{
					if (_finishing)
					{
						return;
					}
					Monitor.Wait(_gate);
				}
				job = _queue.Dequeue();
			}
			if (!Failed)
			{
				try
				{
					_writer.Append(job.Type, job.StartMs, job.EndMs, new ReadOnlySpan<byte>(job.Buffer, 0, job.Length));
				}
				catch (Exception ex)
				{
					Fail("Writing a block failed, the recording stops: " + ex.Message);
				}
			}
			lock (_gate)
			{
				if (job.Buffer != _current)
				{
					_free.Push(job.Buffer);
				}
				Monitor.PulseAll(_gate);
			}
		}
	}

	private void Fail(string message)
	{
		lock (_gate)
		{
			if (_failed)
			{
				return;
			}
			_failed = true;
		}
		_error(message);
	}
}
