using System;

namespace ForgeVisual;

internal sealed class SlotBook
{
	private readonly bool[] _live;

	private readonly bool[] _pinned;

	private readonly int[] _priority;

	private readonly int[] _generation;

	private readonly long[] _started;

	private long _sequence;

	private int _scan;

	internal int Capacity => _live.Length;

	internal int LiveCount { get; private set; }

	internal SlotBook(int capacity)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity", "A pool holds at least one item.");
		}
		_live = new bool[capacity];
		_pinned = new bool[capacity];
		_priority = new int[capacity];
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

	internal int Take(int priority, bool pinned, out bool replaced)
	{
		replaced = false;
		int num = _live.Length;
		for (int i = 0; i < num; i++)
		{
			int num2 = (_scan + i) % num;
			if (!_live[num2])
			{
				_scan = (num2 + 1) % num;
				Start(num2, priority, pinned);
				LiveCount++;
				return num2;
			}
		}
		int num3 = -1;
		for (int j = 0; j < num; j++)
		{
			if (!_pinned[j] && _priority[j] < priority && (num3 < 0 || _priority[j] < _priority[num3] || (_priority[j] == _priority[num3] && _started[j] < _started[num3])))
			{
				num3 = j;
			}
		}
		if (num3 < 0)
		{
			return -1;
		}
		replaced = true;
		Start(num3, priority, pinned);
		return num3;
	}

	internal void Free(int slot)
	{
		if (_live[slot])
		{
			_live[slot] = false;
			_pinned[slot] = false;
			_generation[slot]++;
			LiveCount--;
		}
	}

	internal void Clear()
	{
		for (int i = 0; i < _live.Length; i++)
		{
			Free(i);
		}
	}

	private void Start(int slot, int priority, bool pinned)
	{
		_live[slot] = true;
		_pinned[slot] = pinned;
		_priority[slot] = priority;
		_generation[slot]++;
		_started[slot] = ++_sequence;
	}
}
