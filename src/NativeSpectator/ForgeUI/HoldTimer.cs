using System;

namespace ForgeUI;

internal sealed class HoldTimer
{
	private float _held;

	private bool _fired;

	public float Seconds { get; set; }

	public float ReleaseSeconds { get; set; }

	public float Progress => Ease.Clamp01(_held / Seconds);

	public bool Completed => _fired;

	public HoldTimer(float seconds, float releaseSeconds = 0.25f)
	{
		Seconds = Math.Max(0.01f, seconds);
		ReleaseSeconds = Math.Max(0.01f, releaseSeconds);
	}

	public bool Update(bool down, float dt)
	{
		if (down)
		{
			_held = Math.Min(Seconds, _held + dt);
			if (_held >= Seconds && !_fired)
			{
				_fired = true;
				return true;
			}
			return false;
		}
		_held = Math.Max(0f, _held - dt * Seconds / ReleaseSeconds);
		if (_held <= 0f)
		{
			_fired = false;
		}
		return false;
	}

	public void Reset()
	{
		_held = 0f;
		_fired = false;
	}
}
