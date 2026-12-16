using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal sealed class PooledBodies<T> where T : class
{
	private readonly List<T> _live = new List<T>();

	private readonly Stack<T> _free = new Stack<T>();

	internal int LiveCount => _live.Count;

	internal T this[int index] => _live[index];

	internal T? Reuse(Func<T, bool> usable)
	{
		while (_free.Count > 0)
		{
			T val = _free.Pop();
			if (usable(val))
			{
				return val;
			}
		}
		return null;
	}

	internal void Add(T item)
	{
		_live.Add(item);
	}

	internal void RemoveAt(int index)
	{
		_live.RemoveAt(index);
	}

	internal bool Release(T item, Action<T> hide, bool usable)
	{
		if (!_live.Contains(item))
		{
			return false;
		}
		hide(item);
		_live.Remove(item);
		if (usable)
		{
			_free.Push(item);
		}
		return true;
	}
}
