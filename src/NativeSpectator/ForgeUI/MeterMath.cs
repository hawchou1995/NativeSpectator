using System;

namespace ForgeUI;

internal static class MeterMath
{
	public static float Fraction(float value, float max)
	{
		if (!(max > 0f))
		{
			return 0f;
		}
		return Ease.Clamp01(value / max);
	}

	public static MeterTone Tone(float fraction, float warnAt, float criticalAt, bool higherIsWorse)
	{
		if (higherIsWorse)
		{
			if (!(fraction >= criticalAt))
			{
				if (!(fraction >= warnAt))
				{
					return MeterTone.Normal;
				}
				return MeterTone.Warn;
			}
			return MeterTone.Critical;
		}
		if (!(fraction <= criticalAt))
		{
			if (!(fraction <= warnAt))
			{
				return MeterTone.Normal;
			}
			return MeterTone.Warn;
		}
		return MeterTone.Critical;
	}

	public static int Cells(float fraction, int count)
	{
		if (count <= 0 || fraction <= 0f)
		{
			return 0;
		}
		return Math.Clamp((int)MathF.Ceiling(fraction * (float)count - 0.0001f), 1, count);
	}
}
