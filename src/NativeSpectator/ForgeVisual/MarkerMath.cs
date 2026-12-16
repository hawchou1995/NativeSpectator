using System;
using ForgeUI;

namespace ForgeVisual;

internal static class MarkerMath
{
	internal const float RevealMargin = 3f;

	internal const float RevealHeight = 2.5f;

	internal static float Reveal(float across, float up, float reach)
	{
		return Ease.Clamp01(reach + 3f - across) * Ease.Clamp01(2.5f - Math.Abs(up));
	}

	internal static float Sweep(float age, float seconds)
	{
		if (!(seconds <= 0f))
		{
			return Ease.Clamp01(age / seconds);
		}
		return 1f;
	}

	internal static float Advance(float phase, float perSecond, float seconds)
	{
		float num = phase + Math.Max(0f, perSecond) * Math.Max(0f, seconds);
		return num - (float)Math.Floor(num);
	}

	internal static float Blink(float sinceTick)
	{
		if (!(sinceTick < 0f))
		{
			return (float)Math.Exp((0f - sinceTick) * 7f);
		}
		return 0f;
	}
}
