using System;
using System.Globalization;

namespace ForgeUI;

internal sealed class SegmentBarMotion
{
	public const float Snap = 0.005f;

	private float _flashAt = float.NegativeInfinity;

	private int _segment = int.MinValue;

	private int _number = int.MinValue;

	private bool _critical;

	private bool _started;

	public float Shown { get; private set; }

	public float Alarm { get; private set; }

	public string Readout { get; private set; } = "";

	public void RollUp()
	{
		_started = true;
		Shown = 0f;
	}

	public void Restart()
	{
		_started = (_critical = false);
		_flashAt = float.NegativeInfinity;
		_segment = (_number = int.MinValue);
		Alarm = 0f;
	}

	public void Update(float value, float dt, float now, float easeRate, int segments, bool critical, float failAt, float readoutMax)
	{
		value = Ease.Clamp01(value);
		if (!_started)
		{
			_started = true;
			Shown = value;
		}
		else
		{
			Shown = Ease.Damp(Shown, value, easeRate, dt);
			if (Math.Abs(Shown - value) < 0.005f)
			{
				Shown = value;
			}
		}
		int num = (int)MathF.Ceiling(value * (float)Math.Max(1, segments) - 0.001f);
		if (critical && (!_critical || num < _segment))
		{
			_flashAt = now;
		}
		_critical = critical;
		_segment = num;
		float num2 = now - _flashAt;
		Alarm = ((!critical) ? 0f : ((value < failAt) ? (0.5f + 0.5f * MathF.Cos(now * 22f)) : ((num2 >= 0f && num2 < 0.6f) ? (0.5f + 0.5f * MathF.Cos(num2 * 20f)) : 0f)));
		if (!(readoutMax <= 0f))
		{
			int num3 = (int)MathF.Ceiling(Shown * readoutMax - 0.001f);
			if (num3 != _number)
			{
				_number = num3;
				Readout = num3.ToString(CultureInfo.InvariantCulture);
			}
		}
	}
}
