using System;
using System.Globalization;

namespace ForgeUI;

public static class TimelineMath
{
	public static float Fraction(uint positionMs, uint durationMs)
	{
		if (durationMs != 0)
		{
			return Math.Clamp((float)positionMs / (float)durationMs, 0f, 1f);
		}
		return 0f;
	}

	public static uint At(float x, float left, float width, uint durationMs)
	{
		if (width <= 0f || durationMs == 0)
		{
			return 0u;
		}
		return (uint)Math.Round(Math.Clamp((x - left) / width, 0f, 1f) * (float)durationMs);
	}

	public static int NearestMark(float x, float left, float width, uint durationMs, int count, Func<int, uint> timeOf, float reach)
	{
		int result = -1;
		float num = reach;
		for (int i = 0; i < count; i++)
		{
			float num2 = Math.Abs(left + Fraction(timeOf(i), durationMs) * width - x);
			if (!(num2 > num))
			{
				num = num2;
				result = i;
			}
		}
		return result;
	}

	public static string Clock(uint ms)
	{
		uint num = ms / 1000;
		uint num2 = num / 3600;
		uint num3 = num / 60 % 60;
		uint num4 = num % 60;
		if (num2 == 0)
		{
			return (num / 60).ToString(CultureInfo.InvariantCulture) + ":" + num4.ToString("00", CultureInfo.InvariantCulture);
		}
		return num2.ToString(CultureInfo.InvariantCulture) + ":" + num3.ToString("00", CultureInfo.InvariantCulture) + ":" + num4.ToString("00", CultureInfo.InvariantCulture);
	}

	public static string Speed(float speed)
	{
		return speed.ToString("0.##", CultureInfo.InvariantCulture) + "×";
	}
}
