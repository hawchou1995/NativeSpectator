using System;

namespace ForgeUI;

public sealed class UIToggle : UIControl
{
	private readonly Func<bool> _get;

	private readonly Action<bool> _set;

	private readonly string? _on;

	private readonly string? _off;

	public string On => _on ?? UIKit.Kit.Text("toggle.on");

	public string Off => _off ?? UIKit.Kit.Text("toggle.off");

	public bool Value => _get();

	public UIToggle(string label, Func<bool> get, Action<bool> set, string? on = null, string? off = null)
		: base(label)
	{
		_get = get ?? throw new ArgumentNullException("get");
		_set = set ?? throw new ArgumentNullException("set");
		_on = on;
		_off = off;
	}

	public bool SetValue(bool value)
	{
		if (value == Value)
		{
			return false;
		}
		_set(value);
		return true;
	}

	internal override bool Press(float fraction)
	{
		return SetValue(!Value);
	}

	internal override bool Move(int steps)
	{
		if (steps != 0)
		{
			return SetValue(steps > 0);
		}
		return false;
	}
}
