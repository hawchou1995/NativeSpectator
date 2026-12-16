using System;
using System.IO;
using System.Threading;
using NVorbis;
using NVorbis.Contracts;
using NVorbis.Ogg;

namespace ForgeAudio;

internal static class VorbisDecode
{
	private sealed class BoundedPackets : NVorbis.Contracts.IPacketProvider
	{
		private readonly NVorbis.Contracts.IPacketProvider _inner;

		private readonly CancellationToken _cancellation;

		private readonly int _limit;

		private int _served;

		public bool CanSeek => false;

		public int StreamSerial => _inner.StreamSerial;

		internal BoundedPackets(NVorbis.Contracts.IPacketProvider inner, int limit, CancellationToken cancellation)
		{
			_inner = inner;
			_limit = limit;
			_cancellation = cancellation;
		}

		public IPacket? GetNextPacket()
		{
			_cancellation.ThrowIfCancellationRequested();
			if (++_served > _limit)
			{
				throw new InvalidDataException("Vorbis stream yields more packets than the file can hold.");
			}
			IPacket nextPacket = _inner.GetNextPacket();
			if (nextPacket != null)
			{
				return new Packet(nextPacket);
			}
			return null;
		}

		public IPacket? PeekNextPacket()
		{
			IPacket packet = _inner.PeekNextPacket();
			if (packet != null)
			{
				return new Packet(packet);
			}
			return null;
		}

		public long SeekTo(long granulePos, int preRoll, GetPacketGranuleCount getPacketGranuleCount)
		{
			throw new NotSupportedException("Kit decodes whole clips without seeking.");
		}

		public long GetGranuleCount()
		{
			return _inner.GetGranuleCount();
		}
	}

	private sealed class Packet : IPacket
	{
		private readonly IPacket _inner;

		public bool IsResync => _inner.IsResync;

		public bool IsShort => _inner.IsShort;

		public long? GranulePosition => _inner.GranulePosition;

		public bool IsEndOfStream => false;

		public int BitsRead => _inner.BitsRead;

		public int BitsRemaining => _inner.BitsRemaining;

		public int ContainerOverheadBits => _inner.ContainerOverheadBits;

		internal Packet(IPacket inner)
		{
			_inner = inner;
		}

		public ulong TryPeekBits(int count, out int bitsRead)
		{
			return _inner.TryPeekBits(count, out bitsRead);
		}

		public void SkipBits(int count)
		{
			_inner.SkipBits(count);
		}

		public ulong ReadBits(int count)
		{
			return _inner.ReadBits(count);
		}

		public void Done()
		{
			_inner.Done();
		}

		public void Reset()
		{
			_inner.Reset();
		}
	}

	internal const int ToleranceFrames = 16384;

	private const int ChunkFrames = 16384;

	internal static DecodedAudio Decode(byte[] bytes, OggInfo info, CancellationToken cancellation)
	{
		cancellation.ThrowIfCancellationRequested();
		try
		{
			return DecodeChecked(bytes, info, cancellation);
		}
		catch (Exception ex) when ((!(ex is InvalidDataException) && !(ex is OperationCanceledException)) || 1 == 0)
		{
			throw new InvalidDataException("Vorbis decoder rejected the stream: " + ex.GetType().Name + ": " + ex.Message, ex);
		}
	}

	private static DecodedAudio DecodeChecked(byte[] bytes, OggInfo info, CancellationToken cancellation)
	{
		using ContainerReader containerReader = new ContainerReader(new MemoryStream(bytes, writable: false), closeOnDispose: true);
		NVorbis.Contracts.IPacketProvider stream = null;
		containerReader.NewStreamCallback = delegate(NVorbis.Contracts.IPacketProvider provider)
		{
			if (stream == null)
			{
				stream = provider;
			}
			return true;
		};
		if (!containerReader.TryInit() || stream == null)
		{
			throw new InvalidDataException("No Vorbis stream in the Ogg container.");
		}
		using StreamDecoder streamDecoder = new StreamDecoder(new BoundedPackets(stream, bytes.Length + 16, cancellation))
		{
			ClipSamples = true
		};
		if (streamDecoder.Channels != info.Channels || streamDecoder.SampleRate != info.SampleRate)
		{
			throw new InvalidDataException("Vorbis header disagrees with the Ogg identification page.");
		}
		int channels = info.Channels;
		int num = checked((int)((info.Frames + 16384) * channels));
		float[] array = new float[num];
		int num2 = 0;
		while (true)
		{
			cancellation.ThrowIfCancellationRequested();
			int num3 = Math.Min(16384 * channels, num - num2);
			if (num3 == 0)
			{
				if (streamDecoder.Read(new float[channels], 0, channels) == 0)
				{
					break;
				}
				throw new InvalidDataException("Vorbis audio runs more than " + 16384 + " frames past its declared end.");
			}
			int num4 = streamDecoder.Read(array, num2, num3);
			if (num4 == 0)
			{
				break;
			}
			num2 += num4;
		}
		int num5 = num2 / channels;
		if (num5 <= 0 || info.Frames - num5 > 16384)
		{
			throw new InvalidDataException("Vorbis audio ends " + (info.Frames - num5) + " frames before its declared end.");
		}
		Array.Resize(ref array, (int)Math.Min(num5, info.Frames) * channels);
		for (int i = 0; i < array.Length; i++)
		{
			if (!float.IsFinite(array[i]))
			{
				throw new InvalidDataException("Vorbis decoder produced non-finite samples.");
			}
		}
		return new DecodedAudio(array, channels, info.SampleRate);
	}
}
