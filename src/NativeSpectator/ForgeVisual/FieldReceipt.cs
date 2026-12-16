using System;
using System.Collections.Generic;

namespace ForgeVisual;

public struct FieldReceipt<T> where T : struct
{
	public readonly T Original;

	private T _last;

	private readonly Func<T, T, bool>? _equal;

	private bool _written;

	private bool _lost;

	public FieldReceipt(T original, Func<T, T, bool>? equal = null)
	{
		Original = (_last = original);
		_equal = equal;
		_written = (_lost = false);
	}

	public bool Accepts(T current)
	{
		if (!(_equal?.Invoke(current, _last) ?? EqualityComparer<T>.Default.Equals(current, _last)))
		{
			_lost = true;
		}
		return !_lost;
	}

	public void Written(T current)
	{
		_last = current;
		_written = true;
	}

	public bool Release(T current)
	{
		if (Accepts(current))
		{
			return _written;
		}
		return false;
	}
}
