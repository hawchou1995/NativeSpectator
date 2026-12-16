using System.Collections.Generic;

namespace ForgeCore;

internal sealed class ScopeSwitches<T> where T : class
{
	private readonly List<(T Scope, long Stamp)> _on = new List<(T, long)>();

	private long _clock;

	public T? Current { get; private set; }

	public bool Set(T scope, bool on)
	{
		int num = -1;
		for (int i = 0; i < _on.Count; i++)
		{
			if (_on[i].Scope == scope)
			{
				num = i;
				break;
			}
		}
		if (on && num < 0)
		{
			_on.Add((scope, ++_clock));
		}
		else
		{
			if (on || num < 0)
			{
				return false;
			}
			_on.RemoveAt(num);
		}
		T current = Current;
		Current = null;
		long num2 = long.MinValue;
		foreach (var (current2, num3) in _on)
		{
			if (num3 > num2)
			{
				num2 = num3;
				Current = current2;
			}
		}
		return current != Current;
	}

	public bool IsOn(T scope)
	{
		foreach (var item in _on)
		{
			if (item.Scope == scope)
			{
				return true;
			}
		}
		return false;
	}
}
