using System;

namespace ForgeUI;

internal sealed class WaypointBook
{
	private readonly int[] _generation;

	private readonly long[] _order;

	private readonly bool[] _used;

	private long _next;

	private int _generations;

	public int Capacity => _used.Length;

	public int Count { get; private set; }

	public WaypointBook(int capacity)
	{
		capacity = Math.Max(1, capacity);
		_generation = new int[capacity];
		_order = new long[capacity];
		_used = new bool[capacity];
	}

	public WaypointId Add(out WaypointId dropped)
	{
		dropped = WaypointId.None;
		int num = -1;
		for (int i = 0; i < _used.Length; i++)
		{
			if (num >= 0)
			{
				break;
			}
			if (!_used[i])
			{
				num = i;
			}
		}
		if (num < 0)
		{
			num = 0;
			for (int j = 1; j < _used.Length; j++)
			{
				if (_order[j] < _order[num])
				{
					num = j;
				}
			}
			dropped = new WaypointId(num, _generation[num]);
			Count--;
		}
		_generations = ((_generations == int.MaxValue) ? 1 : (_generations + 1));
		_generation[num] = _generations;
		_order[num] = ++_next;
		_used[num] = true;
		Count++;
		return new WaypointId(num, _generations);
	}

	public int SlotOf(WaypointId id)
	{
		if (id.IsNone || (uint)id.Slot >= (uint)_used.Length || !_used[id.Slot] || _generation[id.Slot] != id.Generation)
		{
			return -1;
		}
		return id.Slot;
	}

	public bool Contains(WaypointId id)
	{
		return SlotOf(id) >= 0;
	}

	public bool Used(int slot)
	{
		if ((uint)slot < (uint)_used.Length)
		{
			return _used[slot];
		}
		return false;
	}

	public bool Remove(WaypointId id)
	{
		int num = SlotOf(id);
		if (num < 0)
		{
			return false;
		}
		_used[num] = false;
		Count--;
		return true;
	}

	public void Clear()
	{
		Array.Clear(_used);
		Count = 0;
	}
}
