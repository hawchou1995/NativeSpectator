using System;

namespace ForgeUI;

public sealed class PointerToggle : IDisposable
{
	private readonly PointerHold _hold;

	private readonly TapOrHold _key = new TapOrHold();

	private bool _enabled;

	public string Owner => _hold.Owner;

	public bool Enabled
	{
		get
		{
			return _enabled;
		}
		set
		{
			_enabled = value;
			_key.Set(on: false);
			_hold.Active = false;
		}
	}

	public bool Using
	{
		get
		{
			if (_enabled)
			{
				return _key.On;
			}
			return false;
		}
	}

	internal PointerToggle(PointerHold hold)
	{
		_hold = hold;
		_hold.Active = false;
	}

	public void Set(bool usingScreen)
	{
		_key.Set(usingScreen);
		_hold.Active = Using;
	}

	internal void Update(bool held, bool pressed, bool released, float now)
	{
		if (_enabled)
		{
			_key.Update(held, pressed, released, now);
		}
		_hold.Active = Using;
	}

	public void Dispose()
	{
		_enabled = false;
		HudPointer.Release(this);
		_hold.Dispose();
	}
}
