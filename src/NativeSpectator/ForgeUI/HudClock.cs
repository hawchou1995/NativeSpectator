using System;
using System.Globalization;

namespace ForgeUI;

public static class HudClock
{
	public static long Seconds(double seconds)
	{
		if (!double.IsFinite(seconds) || !(seconds > 0.0))
		{
			return 0L;
		}
		return (long)Math.Ceiling(seconds);
	}

	public static string Text(double seconds)
	{
		long num = Seconds(seconds);
		long num2 = num / 3600;
		long num3 = num / 60 % 60;
		long num4 = num % 60;
		string text = num3.ToString("00", CultureInfo.InvariantCulture) + ":" + num4.ToString("00", CultureInfo.InvariantCulture);
		if (num2 <= 0)
		{
			return text;
		}
		return num2.ToString(CultureInfo.InvariantCulture) + ":" + text;
	}
}
