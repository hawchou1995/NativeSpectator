using System;

namespace ForgeUI;

public abstract class UIPick : UIControl
{
	private readonly Func<int> _get;

	private readonly Action<int> _set;

	public int Count { get; }

	public int Value => Math.Clamp(_get(), 0, Count - 1);

	private protected UIPick(string label, int count, Func<int> get, Action<int> set)
		: base(label)
	{
		if (count == 0)
		{
			throw new ArgumentException("a pick needs at least one option");
		}
		Count = count;
		_get = get ?? throw new ArgumentNullException("get");
		_set = set ?? throw new ArgumentNullException("set");
	}

	public bool SetValue(int index)
	{
		int num = Math.Clamp(index, 0, Count - 1);
		if (num == Value)
		{
			return false;
		}
		_set(num);
		return true;
	}

	internal override bool Press(float fraction)
	{
		return SetValue(Math.Clamp((int)(fraction * (float)Count), 0, Count - 1));
	}

	internal override bool Move(int steps)
	{
		return SetValue(Value + steps);
	}
}
