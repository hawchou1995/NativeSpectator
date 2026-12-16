namespace ForgeUI;

public sealed class TapOrHold
{
	private bool _latched;

	private float _downAt = -1f;

	public float TapSeconds { get; set; } = 0.25f;

	public bool On { get; private set; }

	public bool Update(bool held, bool pressed, bool released, float now)
	{
		if (pressed)
		{
			_downAt = now;
		}
		if (released && _downAt >= 0f && now - _downAt < TapSeconds)
		{
			_latched = !_latched;
		}
		if (released)
		{
			_downAt = -1f;
		}
		On = held || _latched;
		return On;
	}

	public void Set(bool on)
	{
		_latched = on;
		_downAt = -1f;
		On = on;
	}
}
