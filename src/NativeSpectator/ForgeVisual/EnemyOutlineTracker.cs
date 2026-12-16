using System;
using ForgeCore;

namespace ForgeVisual;

public sealed class EnemyOutlineTracker
{
	private bool[] _used = new bool[64];

	private int[] _generation = new int[64];

	private float[] _x = new float[64];

	private float[] _y = new float[64];

	private float[] _z = new float[64];

	private EnemyAlert[] _state = new EnemyAlert[64];

	private int _high;

	private int _cursor;

	private int[] _selSlot = new int[128];

	private int[] _selGen = new int[128];

	private EnemyAlert[] _selState = new EnemyAlert[128];

	private readonly int[] _newSlot = new int[128];

	private readonly float[] _newDist = new float[128];

	private int[] _nextSlot = new int[128];

	private int[] _nextGen = new int[128];

	private EnemyAlert[] _nextState = new EnemyAlert[128];

	public int Capacity => _high;

	public int SelectedCount { get; private set; }

	public bool Used(int slot)
	{
		if (slot >= 0 && slot < _high)
		{
			return _used[slot];
		}
		return false;
	}

	public int Generation(int slot)
	{
		if (!Used(slot))
		{
			return 0;
		}
		return _generation[slot];
	}

	public EnemyAlert State(int slot)
	{
		if (!Used(slot))
		{
			return EnemyAlert.Off;
		}
		return _state[slot];
	}

	public int NextSlot(int slotCount)
	{
		if (slotCount <= 0)
		{
			return -1;
		}
		if (_cursor >= slotCount)
		{
			_cursor = 0;
		}
		return _cursor++;
	}

	public void Set(int slot, int generation, float x, float y, float z, EnemyAlert state)
	{
		if (slot >= 0)
		{
			if (slot >= _used.Length)
			{
				Grow(slot + 1);
			}
			if (slot >= _high)
			{
				_high = slot + 1;
			}
			_used[slot] = true;
			_generation[slot] = generation;
			_x[slot] = x;
			_y[slot] = y;
			_z[slot] = z;
			_state[slot] = state;
		}
	}

	public bool Release(int slot)
	{
		if (!Used(slot))
		{
			return false;
		}
		_used[slot] = false;
		_state[slot] = EnemyAlert.Off;
		return IsSelected(slot);
	}

	public bool IsSelected(int slot)
	{
		for (int i = 0; i < SelectedCount; i++)
		{
			if (_selSlot[i] == slot)
			{
				return true;
			}
		}
		return false;
	}

	public int SelectedSlot(int index)
	{
		return _selSlot[index];
	}

	public EnemyAlert SelectedState(int index)
	{
		return _selState[index];
	}

	public void ClearSelection()
	{
		SelectedCount = 0;
	}

	public bool Select(EnemyOutlineStyle style, float cx, float cy, float cz, float fx, float fy, float fz)
	{
		int num = Math.Clamp(style.MaxEnemies, 1, 128);
		float num2 = style.Range * style.Range;
		float num3 = 9f;
		int num4 = 0;
		for (int i = 0; i < _high; i++)
		{
			if (!_used[i] || _state[i] == EnemyAlert.Off)
			{
				continue;
			}
			float num5 = _x[i] - cx;
			float num6 = _y[i] - cy;
			float num7 = _z[i] - cz;
			float num8 = num5 * num5 + num6 * num6 + num7 * num7;
			if (!(num8 > num2) && (!(num8 > num3) || !(num5 * fx + num6 * fy + num7 * fz < -0.1f * MathF.Sqrt(num8))) && (num4 != num || !(num8 >= _newDist[num4 - 1])))
			{
				int num9 = ((num4 < num) ? num4++ : (num4 - 1));
				while (num9 > 0 && _newDist[num9 - 1] > num8)
				{
					_newDist[num9] = _newDist[num9 - 1];
					_newSlot[num9] = _newSlot[num9 - 1];
					num9--;
				}
				_newDist[num9] = num8;
				_newSlot[num9] = i;
			}
		}
		for (int j = 0; j < num4; j++)
		{
			int num10 = _newSlot[j];
			int num11 = j;
			while (num11 > 0 && _nextSlot[num11 - 1] > num10)
			{
				_nextSlot[num11] = _nextSlot[num11 - 1];
				num11--;
			}
			_nextSlot[num11] = num10;
		}
		bool flag = num4 != SelectedCount;
		for (int k = 0; k < num4; k++)
		{
			int num12 = _nextSlot[k];
			_nextGen[k] = _generation[num12];
			_nextState[k] = _state[num12];
			if (!flag && (_selSlot[k] != num12 || _selGen[k] != _nextGen[k] || _selState[k] != _nextState[k]))
			{
				flag = true;
			}
		}
		if (!flag)
		{
			return false;
		}
		int[] nextSlot = _nextSlot;
		int[] selSlot = _selSlot;
		_selSlot = nextSlot;
		_nextSlot = selSlot;
		selSlot = _nextGen;
		nextSlot = _selGen;
		_selGen = selSlot;
		_nextGen = nextSlot;
		EnemyAlert[] nextState = _nextState;
		EnemyAlert[] selState = _selState;
		_selState = nextState;
		_nextState = selState;
		SelectedCount = num4;
		return true;
	}

	private void Grow(int needed)
	{
		int num;
		for (num = _used.Length; num < needed; num *= 2)
		{
		}
		Array.Resize(ref _used, num);
		Array.Resize(ref _generation, num);
		Array.Resize(ref _x, num);
		Array.Resize(ref _y, num);
		Array.Resize(ref _z, num);
		Array.Resize(ref _state, num);
	}
}
