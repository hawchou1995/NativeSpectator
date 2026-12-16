using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class KeyframeStates
{
	private readonly Dictionary<StateKey, byte[]> _live = new Dictionary<StateKey, byte[]>();

	internal int Count => _live.Count;

	internal void Set(ushort kind, ulong key, ReadOnlySpan<byte> payload, int track = 0, byte anchor = 0)
	{
		StateKey key2 = new StateKey(kind, key, track, anchor);
		byte[] value;
		if (EventKind.Ends(kind, payload))
		{
			_live.Remove(key2);
		}
		else if (_live.TryGetValue(key2, out value) && value.Length == payload.Length)
		{
			payload.CopyTo(value);
		}
		else
		{
			_live[key2] = payload.ToArray();
		}
	}

	internal bool Holds(ushort kind, ulong key, ReadOnlySpan<byte> payload, int track = 0, byte anchor = 0)
	{
		if (_live.TryGetValue(new StateKey(kind, key, track, anchor), out byte[] value))
		{
			return payload.SequenceEqual(value);
		}
		return false;
	}

	internal void Write(BlockPipeline pipeline, uint nowMs)
	{
		foreach (var (stateKey2, array2) in _live)
		{
			pipeline.Event(nowMs, stateKey2.Kind, array2);
		}
	}

	internal void Clear()
	{
		_live.Clear();
	}
}
