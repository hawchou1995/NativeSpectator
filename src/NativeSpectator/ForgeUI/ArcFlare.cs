using System;

namespace ForgeUI;

internal struct ArcFlare
{
	private float _until;

	private MeterTone _tone;

	private bool _refilling;

	public void Flare(float now, float seconds)
	{
		_until = now + Math.Max(0f, seconds);
	}

	public float Alpha(MeterTone tone, bool refilling, float now, float steady, float seconds)
	{
		if ((int)tone > (int)_tone || (refilling && !_refilling))
		{
			Flare(now, seconds);
		}
		_tone = tone;
		_refilling = refilling;
		if (tone != MeterTone.Critical && !(now < _until))
		{
			return Ease.Clamp01(steady);
		}
		return 1f;
	}
}
