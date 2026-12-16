using System;
using System.Globalization;

namespace ForgeUI;

public static class NumberText
{
	private const int WholeLimit = 1000;

	private static readonly string[] Whole = new string[1000];

	private static readonly string[] Tenths = new string[100];

	private static readonly string[] Percents = new string[101];

	private static readonly string[] MeterTexts = new string[1000];

	public static string Tabular(string digits)
	{
		return "<mspace=0.6em>" + digits + "</mspace>";
	}

	private static string Make(int n)
	{
		return n.ToString(CultureInfo.InvariantCulture);
	}

	public static string Count(int n)
	{
		if (n < 0 || n >= 1000)
		{
			return Make(n);
		}
		ref string reference = ref Whole[n];
		return reference ?? (reference = Make(n));
	}

	public static string Left(float seconds)
	{
		if (seconds <= 0f)
		{
			return Count(0);
		}
		int num = (int)MathF.Ceiling(seconds * 10f - 0.0001f);
		if (num >= 100)
		{
			return Count((int)MathF.Ceiling(seconds - 0.0001f));
		}
		ref string reference = ref Tenths[num];
		return reference ?? (reference = Make(num / 10) + "." + Make(num % 10));
	}

	public static string Damage(float amount)
	{
		int num = (int)MathF.Round(Math.Max(0f, amount) * 10f);
		if (num >= 100)
		{
			return Count((int)MathF.Round(amount));
		}
		ref string reference = ref Tenths[num];
		return reference ?? (reference = Make(num / 10) + "." + Make(num % 10));
	}

	public static string Percent(int n)
	{
		n = Math.Clamp(n, 0, 100);
		ref string reference = ref Percents[n];
		return reference ?? (reference = Make(n) + "%");
	}

	public static string Meters(int n)
	{
		if (n < 0)
		{
			n = 0;
		}
		if (n >= 1000)
		{
			return Make(n) + " m";
		}
		ref string reference = ref MeterTexts[n];
		return reference ?? (reference = Make(n) + " m");
	}
}
