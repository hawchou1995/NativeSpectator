using System;

namespace ForgeVisual;

internal sealed class OutlineClaims
{
	private long[] _key = new long[16];

	private long[] _stamp = new long[16];

	private int[] _priority = new int[16];

	private int[] _generation = new int[16];

	private float[] _until = new float[16];

	private bool[] _used = new bool[16];

	private int _high;

	private int _live;

	private long _clock;

	public int Capacity => _high;

	public int Count => _live;

	public bool Live(int slot)
	{
		if (slot >= 0 && slot < _high)
		{
			return _used[slot];
		}
		return false;
	}

	public long Key(int slot)
	{
		return _key[slot];
	}

	public int Priority(int slot)
	{
		return _priority[slot];
	}

	public int Generation(int slot)
	{
		if (slot < 0 || slot >= _high)
		{
			return 0;
		}
		return _generation[slot];
	}

	public int Add(long key, int priority, float until)
	{
		int num = -1;
		for (int i = 0; i < _high; i++)
		{
			if (!_used[i])
			{
				num = i;
				break;
			}
		}
		if (num < 0)
		{
			if (_high == _used.Length)
			{
				Grow();
			}
			num = _high++;
		}
		_used[num] = true;
		_key[num] = key;
		_priority[num] = priority;
		_until[num] = until;
		_stamp[num] = ++_clock;
		_live++;
		return num;
	}

	public bool Remove(int slot, int generation)
	{
		if (!Live(slot) || _generation[slot] != generation)
		{
			return false;
		}
		Free(slot);
		return true;
	}

	public bool Expire(float now)
	{
		bool result = false;
		for (int i = 0; i < _high; i++)
		{
			if (_used[i] && now >= _until[i])
			{
				Free(i);
				result = true;
			}
		}
		return result;
	}

	public int Winner(long key)
	{
		int num = -1;
		for (int i = 0; i < _high; i++)
		{
			if (_used[i] && _key[i] == key && (num < 0 || _priority[i] > _priority[num] || (_priority[i] == _priority[num] && _stamp[i] > _stamp[num])))
			{
				num = i;
			}
		}
		return num;
	}

	public bool Overrides(long key, int priority)
	{
		int num = Winner(key);
		if (num >= 0)
		{
			return _priority[num] >= priority;
		}
		return false;
	}

	public void Clear()
	{
		for (int i = 0; i < _high; i++)
		{
			if (_used[i])
			{
				Free(i);
			}
		}
	}

	private void Free(int slot)
	{
		_used[slot] = false;
		_generation[slot]++;
		_live--;
	}

	private void Grow()
	{
		int newSize = _used.Length * 2;
		Array.Resize(ref _key, newSize);
		Array.Resize(ref _stamp, newSize);
		Array.Resize(ref _priority, newSize);
		Array.Resize(ref _generation, newSize);
		Array.Resize(ref _until, newSize);
		Array.Resize(ref _used, newSize);
	}
}
