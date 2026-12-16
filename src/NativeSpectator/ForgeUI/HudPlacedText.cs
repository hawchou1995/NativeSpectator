using System;
using System.Globalization;

namespace ForgeUI;

public static class HudPlacedText
{
	private static readonly string[] Value = new string[2] { "{value}", "{数值}" };

	private static readonly string[] Maximum = new string[2] { "{max}", "{最大值}" };

	private static readonly string[] Percent = new string[2] { "{percent}", "{百分比}" };

	private static readonly string[] Clock = new string[2] { "{time}", "{时间}" };

	public static int FirstPlaceholder(string text)
	{
		int num = -1;
		string[][] array = new string[4][] { Value, Maximum, Percent, Clock };
		foreach (string[] array2 in array)
		{
			foreach (string value in array2)
			{
				int num2 = text.IndexOf(value, StringComparison.Ordinal);
				if (num2 >= 0 && (num < 0 || num2 < num))
				{
					num = num2;
				}
			}
		}
		return num;
	}

	public static string Fill(string text, long value, long maximum, int percent, string clock)
	{
		if (text.IndexOf('{') < 0)
		{
			return text;
		}
		return Put(Put(Put(Put(text, Value, value.ToString(CultureInfo.InvariantCulture)), Maximum, maximum.ToString(CultureInfo.InvariantCulture)), Percent, percent.ToString(CultureInfo.InvariantCulture) + "%"), Clock, clock);
	}

	private static string Put(string text, string[] names, string shown)
	{
		foreach (string oldValue in names)
		{
			text = text.Replace(oldValue, shown);
		}
		return text;
	}
}
