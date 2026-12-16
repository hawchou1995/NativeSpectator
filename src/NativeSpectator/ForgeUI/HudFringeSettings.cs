using System;

namespace ForgeUI;

public sealed class HudFringeSettings
{
	private float _pulseSeconds;

	private float _pulseStart = float.NaN;

	private float _pulseBoost;

	public bool Enabled { get; set; } = true;

	public float Pixels { get; set; } = 1f;

	public float Strength { get; set; } = 0.16f;

	public void Pulse(float seconds, float boost = 3f)
	{
		if (seconds > 0f && boost > 1f)
		{
			_pulseSeconds = seconds;
			_pulseBoost = boost;
			_pulseStart = float.NaN;
		}
	}

	public float Boost(float now)
	{
		if (_pulseSeconds <= 0f)
		{
			return 1f;
		}
		if (float.IsNaN(_pulseStart))
		{
			_pulseStart = now;
		}
		float num = (now - _pulseStart) / _pulseSeconds;
		if (num >= 1f || num < 0f)
		{
			_pulseSeconds = 0f;
			return 1f;
		}
		return 1f + (_pulseBoost - 1f) * (1f - num);
	}

	public float Effective(bool playerOn, float now)
	{
		if (!(Enabled && playerOn) || !(Pixels > 0f))
		{
			return 0f;
		}
		return Math.Clamp(Strength * Boost(now), 0f, 1f);
	}
}
