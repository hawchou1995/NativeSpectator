using System;

namespace ForgeUI;

internal sealed class PieceActivity
{
	private bool[] _on = new bool[16];

	private int _count;

	internal int Lit { get; private set; }

	internal void Added(bool on)
	{
		if (_count == _on.Length)
		{
			Array.Resize(ref _on, _count * 2);
		}
		_on[_count++] = on;
		if (on)
		{
			Lit = _count;
		}
	}

	internal bool Wake(int index)
	{
		if (index >= Lit)
		{
			Lit = index + 1;
		}
		if (_on[index])
		{
			return false;
		}
		_on[index] = true;
		return true;
	}

	internal bool Sleep(int index)
	{
		if (!_on[index])
		{
			return false;
		}
		_on[index] = false;
		return true;
	}

	internal void Settled(int used)
	{
		if (Lit > used)
		{
			Lit = used;
		}
	}

	internal void Clear()
	{
		_count = 0;
		Lit = 0;
	}
}
