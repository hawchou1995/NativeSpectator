using System;

namespace ForgeVisual;

internal sealed class DecalSlots
{
	private readonly bool[] _live;

	private readonly int[] _generation;

	private readonly long[] _started;

	private long _sequence;

	internal int Capacity => _live.Length;

	internal int LiveCount { get; private set; }

	internal DecalSlots(int capacity)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity", "A set of marks holds at least one.");
		}
		_live = new bool[capacity];
		_generation = new int[capacity];
		_started = new long[capacity];
	}

	internal bool Live(int slot)
	{
		return _live[slot];
	}

	internal int Generation(int slot)
	{
		return _generation[slot];
	}

	internal int Take()
	{
		int num = -1;
		for (int i = 0; i < _live.Length; i++)
		{
			if (!_live[i])
			{
				num = i;
				break;
			}
			if (num < 0 || _started[i] < _started[num])
			{
				num = i;
			}
		}
		if (!_live[num])
		{
			LiveCount++;
		}
		_live[num] = true;
		_generation[num]++;
		_started[num] = ++_sequence;
		return num;
	}

	internal bool Current(int slot, int generation)
	{
		if (slot >= 0 && slot < _live.Length && _live[slot])
		{
			return _generation[slot] == generation;
		}
		return false;
	}

	internal void End(int slot)
	{
		if (_live[slot])
		{
			_live[slot] = false;
			_generation[slot]++;
			LiveCount--;
		}
	}

	internal void Clear()
	{
		for (int i = 0; i < _live.Length; i++)
		{
			End(i);
		}
	}
}
