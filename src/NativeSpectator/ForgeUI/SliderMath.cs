using System;
using System.Globalization;

namespace ForgeUI;

internal static class SliderMath
{
	internal static float Snap(float value, float min, float max, float step)
	{
		if (!float.IsFinite(value))
		{
			return min;
		}
		float num = Math.Min(min, max);
		float max2 = Math.Max(min, max);
		value = Math.Clamp(value, num, max2);
		if (step > 0f && float.IsFinite(step))
		{
			value = Math.Clamp(num + MathF.Round((value - num) / step) * step, num, max2);
		}
		return value;
	}

	internal static float Fraction(float value, float min, float max)
	{
		float num = max - min;
		if (!(Math.Abs(num) > 1E-06f) || !float.IsFinite(value))
		{
			return 0f;
		}
		return Math.Clamp((value - min) / num, 0f, 1f);
	}

	internal static float ValueAtFraction(float fraction, float min, float max, float step)
	{
		return Snap(min + (max - min) * (float.IsFinite(fraction) ? Math.Clamp(fraction, 0f, 1f) : 0f), min, max, step);
	}

	internal static float Nudge(float value, int steps, float min, float max, float step)
	{
		return Snap(Snap(value, min, max, step) + (float)steps * ((step > 0f) ? step : (Math.Abs(max - min) / 100f)), min, max, step);
	}

	internal static string Text(float value, float step)
	{
		int num = ((step <= 0f) ? 2 : ((!(step >= 1f)) ? Math.Clamp((int)MathF.Ceiling(0f - MathF.Log10(step) - 0.0001f), 0, 4) : 0));
		return (float.IsFinite(value) ? value : 0f).ToString("F" + num.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
	}

	internal static float Step(float position, float delta, float left, float right)
	{
		if (!float.IsFinite(position) || !float.IsFinite(delta))
		{
			return left;
		}
		return Math.Clamp(position - delta, Math.Min(left, right), Math.Max(left, right));
	}

	internal static float ValueAt(float position, float left, float right)
	{
		if (!(right > left))
		{
			return 0f;
		}
		return Fraction(position, left, right);
	}

	internal static float PositionOf(float value, float left, float right)
	{
		return left + (right - left) * Fraction(value, 0f, 1f);
	}

	internal static string Text(float value)
	{
		return ((int)MathF.Round(Fraction(value, 0f, 1f) * 100f)).ToString(CultureInfo.InvariantCulture);
	}
}
