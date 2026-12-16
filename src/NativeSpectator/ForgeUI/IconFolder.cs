using System;
using System.Collections.Generic;

namespace ForgeUI;

internal static class IconFolder
{
	public const int LargeScreenLines = 1440;

	private const string Double = "@2x";

	public static bool UseDouble(int screenHeight)
	{
		return screenHeight > 1440;
	}

	public static List<string> Names(IReadOnlyCollection<string> files, IReadOnlyList<string> asked)
	{
		List<string> list = new List<string>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (string item in asked)
		{
			if (!item.EndsWith("*", StringComparison.Ordinal) && hashSet.Add(item))
			{
				list.Add(item);
			}
		}
		foreach (string item2 in asked)
		{
			if (!item2.EndsWith("*", StringComparison.Ordinal))
			{
				continue;
			}
			string value = item2.Substring(0, item2.Length - 1);
			List<string> list2 = new List<string>();
			foreach (string file in files)
			{
				string text = BaseName(file);
				if (text.StartsWith(value, StringComparison.Ordinal) && hashSet.Add(text))
				{
					list2.Add(text);
				}
			}
			list2.Sort(StringComparer.Ordinal);
			list.AddRange(list2);
		}
		return list;
	}

	public static string? Pick(IReadOnlyCollection<string> files, string name, bool wantDouble)
	{
		string text = null;
		string text2 = null;
		foreach (string file in files)
		{
			if (file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
			{
				string a = file.Substring(0, file.Length - 4);
				if (string.Equals(a, name, StringComparison.Ordinal))
				{
					text = file;
				}
				else if (string.Equals(a, name + "@2x", StringComparison.Ordinal))
				{
					text2 = file;
				}
			}
		}
		object obj;
		if (!wantDouble)
		{
			obj = text;
			if (obj == null)
			{
				return text2;
			}
		}
		else
		{
			obj = text2 ?? text;
		}
		return (string?)obj;
	}

	private static string BaseName(string file)
	{
		string text = (file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? file.Substring(0, file.Length - 4) : file);
		if (!text.EndsWith("@2x", StringComparison.Ordinal))
		{
			return text;
		}
		return text.Substring(0, text.Length - "@2x".Length);
	}
}
