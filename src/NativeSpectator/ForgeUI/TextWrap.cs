using System;
using System.Collections.Generic;

namespace ForgeUI;

internal static class TextWrap
{
	public static int Lines(string text, float px, float width, int maxLines, List<string> lines)
	{
		return Lines(text, (string s) => TextWidth.Estimate(s, px), width, maxLines, lines);
	}

	public static int Lines(string text, Func<string, float> measure, float width, int maxLines, List<string> lines)
	{
		lines.Clear();
		if (string.IsNullOrEmpty(text) || maxLines < 1)
		{
			return 0;
		}
		int i = 0;
		while (i < text.Length && lines.Count < maxLines)
		{
			int j = i;
			int num = -1;
			for (; j < text.Length && text[j] != '\n' && (!(measure(text.Substring(i, j - i + 1)) > width) || j <= i); j++)
			{
				if (text[j] == ' ')
				{
					num = j;
					continue;
				}
				bool flag;
				switch (text[j])
				{
				case '、':
				case '。':
				case '，':
				case '：':
				case '；':
					flag = true;
					break;
				default:
					flag = false;
					break;
				}
				if (flag)
				{
					num = j + 1;
				}
			}
			int num2 = ((j >= text.Length || text[j] == '\n' || num <= i) ? j : num);
			lines.Add(text.Substring(i, num2 - i).TrimEnd());
			i = num2;
			if (i < text.Length && (text[i] == '\n' || text[i] == ' '))
			{
				i++;
			}
			for (; i < text.Length && text[i] == ' '; i++)
			{
			}
		}
		if (i < text.Length && lines.Count > 0)
		{
			string text2 = lines[lines.Count - 1];
			while (text2.Length > 0 && measure(text2 + "…") > width)
			{
				text2 = text2.Substring(0, text2.Length - 1);
			}
			lines[lines.Count - 1] = text2 + "…";
		}
		return lines.Count;
	}
}
