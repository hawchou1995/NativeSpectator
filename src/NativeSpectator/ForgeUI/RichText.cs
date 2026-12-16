using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ForgeUI;

internal static class RichText
{
	private const string Open = "<noparse>";

	private const string Close = "</noparse>";

	internal static string Plain(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (text.IndexOf('<') < 0)
		{
			return text;
		}
		return "<noparse>" + text.Replace("</noparse>", "<\u200b/noparse>") + "</noparse>";
	}

	internal static string StripTags(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (text.IndexOf('<') < 0)
		{
			return text;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		for (int i = 0; i < text.Length; i++)
		{
			if (TagAt(text, i, out var _, out var _, out var end))
			{
				i = end;
			}
			else
			{
				stringBuilder.Append(text[i]);
			}
		}
		return stringBuilder.ToString();
	}

	internal static bool TagAt(string text, int i, out bool closing, out int start, out int end)
	{
		closing = false;
		start = (end = i + 1);
		if (text[i] != '<')
		{
			return false;
		}
		closing = start < text.Length && text[start] == '/';
		if (closing)
		{
			start = (end = i + 2);
		}
		if (start >= text.Length || (!char.IsLetter(text[start]) && text[start] != '#'))
		{
			return false;
		}
		while (end < text.Length && text[end] != '>' && text[end] != '<' && text[end] != '\n')
		{
			end++;
		}
		if (end < text.Length)
		{
			return text[end] == '>';
		}
		return false;
	}

	private static void Colours<T>(List<T> stack, bool closing, string tag, Func<string, T> read)
	{
		if (tag.StartsWith("color", StringComparison.OrdinalIgnoreCase))
		{
			if (closing)
			{
				if (stack.Count > 0)
				{
					stack.RemoveAt(stack.Count - 1);
				}
			}
			else
			{
				int num = tag.IndexOf('=');
				stack.Add(read((num > 0) ? tag.Substring(num + 1) : ""));
			}
		}
		else if (!closing && tag[0] == '#')
		{
			stack.Add(read(tag));
		}
	}

	internal static string Highlights(string? text, List<(int Start, int End)> spans)
	{
		spans.Clear();
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (text.IndexOf('<') < 0)
		{
			return text;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length);
		List<bool> list = new List<bool>();
		int num = -1;
		for (int i = 0; i < text.Length; i++)
		{
			char value = text[i];
			if (TagAt(text, i, out var closing, out var start, out var end))
			{
				Colours(list, closing, text.Substring(start, end - start), Accent);
				i = end;
				continue;
			}
			bool flag = list.Count > 0 && list[list.Count - 1];
			if (flag && num < 0)
			{
				num = stringBuilder.Length;
			}
			else if (!flag && num >= 0)
			{
				spans.Add((num, stringBuilder.Length));
				num = -1;
			}
			stringBuilder.Append(value);
		}
		if (num >= 0)
		{
			spans.Add((num, stringBuilder.Length));
		}
		return stringBuilder.ToString();
	}

	internal static string Toned(string? text, string highlightHex, string warningHex)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (text.IndexOf('<') < 0)
		{
			return text;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length + 32);
		StringBuilder stringBuilder2 = new StringBuilder(text.Length);
		List<byte> list = new List<byte>();
		byte b = 0;
		for (int i = 0; i < text.Length; i++)
		{
			char value = text[i];
			if (TagAt(text, i, out var closing, out var start, out var end))
			{
				Colours(list, closing, text.Substring(start, end - start), Tone);
				i = end;
				continue;
			}
			byte b2 = (byte)((list.Count > 0) ? list[list.Count - 1] : 0);
			if (b2 != b)
			{
				Flush(stringBuilder, stringBuilder2, b, highlightHex, warningHex);
				b = b2;
			}
			stringBuilder2.Append(value);
		}
		Flush(stringBuilder, stringBuilder2, b, highlightHex, warningHex);
		return stringBuilder.ToString();
	}

	private static void Flush(StringBuilder into, StringBuilder run, byte tone, string highlightHex, string warningHex)
	{
		if (run.Length != 0)
		{
			string value = Plain(run.ToString());
			run.Clear();
			if (tone == 0)
			{
				into.Append(value);
			}
			else
			{
				into.Append("<color=#").Append((tone == 2) ? warningHex : highlightHex).Append('>')
					.Append(value)
					.Append("</color>");
			}
		}
	}

	private static byte Tone(string value)
	{
		if (Accent(value))
		{
			if (!Red(value))
			{
				return 1;
			}
			return 2;
		}
		return 0;
	}

	private static bool Red(string value)
	{
		string text = value.Trim().Trim('"', '\'');
		if (text.Length == 0)
		{
			return false;
		}
		if (text[0] != '#')
		{
			return text.Equals("red", StringComparison.OrdinalIgnoreCase);
		}
		if (!Rgb(text, out var r, out var g, out var bl))
		{
			return false;
		}
		float num = Math.Max(r, Math.Max(g, bl));
		float num2 = Math.Min(r, Math.Min(g, bl));
		if (num != r || num - num2 <= 0f)
		{
			return false;
		}
		float num3 = 60f * (g - bl) / (num - num2);
		if (num3 <= 20f)
		{
			return num3 >= -20f;
		}
		return false;
	}

	private static bool Rgb(string v, out float r, out float g, out float bl)
	{
		r = (g = (bl = 0f));
		string text = v.Substring(1);
		int length = text.Length;
		if ((uint)(length - 3) <= 1u)
		{
			text = string.Concat(text[0], text[0], text[1], text[1], text[2], text[2]);
		}
		if (text.Length < 6 || !int.TryParse(text.Substring(0, 6), NumberStyles.HexNumber, null, out var result))
		{
			return false;
		}
		r = (result >> 16) & 0xFF;
		g = (result >> 8) & 0xFF;
		bl = result & 0xFF;
		return true;
	}

	internal static bool Accent(string value)
	{
		string text = value.Trim().Trim('"', '\'');
		if (text.Length == 0)
		{
			return false;
		}
		if (text[0] != '#')
		{
			if (!text.Equals("white", StringComparison.OrdinalIgnoreCase) && !text.Equals("black", StringComparison.OrdinalIgnoreCase) && !text.Equals("grey", StringComparison.OrdinalIgnoreCase))
			{
				return !text.Equals("gray", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
		if (!Rgb(text, out var r, out var g, out var bl))
		{
			return false;
		}
		float num = Math.Max(r, Math.Max(g, bl));
		float num2 = Math.Min(r, Math.Min(g, bl));
		if (num > 40f)
		{
			return (num - num2) / num > 0.2f;
		}
		return false;
	}

	internal static string Mark(string line, int start, IReadOnlyList<(int Start, int End)> spans, string colourHex)
	{
		if (spans.Count == 0 || line.Length == 0)
		{
			return Plain(line);
		}
		StringBuilder stringBuilder = new StringBuilder(line.Length + 32);
		int num = 0;
		while (num < line.Length)
		{
			bool flag = Lit(start + num, spans);
			int i;
			for (i = num + 1; i < line.Length && Lit(start + i, spans) == flag; i++)
			{
			}
			string value = Plain(line.Substring(num, i - num));
			if (flag)
			{
				stringBuilder.Append("<color=#").Append(colourHex).Append('>')
					.Append(value)
					.Append("</color>");
			}
			else
			{
				stringBuilder.Append(value);
			}
			num = i;
		}
		return stringBuilder.ToString();
	}

	internal static string? ScriptSized(string text, int percent)
	{
		bool flag = false;
		for (int i = 0; i < text.Length; i++)
		{
			if (Wide(text[i]))
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length + 32);
		int num = 0;
		while (num < text.Length)
		{
			bool flag2 = Wide(text[num]);
			int j;
			for (j = num + 1; j < text.Length && Wide(text[j]) == flag2; j++)
			{
			}
			string value = Plain(text.Substring(num, j - num));
			if (flag2)
			{
				stringBuilder.Append("<size=").Append(percent).Append("%>")
					.Append(value)
					.Append("</size>");
			}
			else
			{
				stringBuilder.Append(value);
			}
			num = j;
		}
		return stringBuilder.ToString();
	}

	private static bool Wide(char c)
	{
		if (c >= '豈')
		{
			if (c >= '\uff00')
			{
				if (c <= '\uffef')
				{
					goto IL_0046;
				}
			}
			else if (c <= '\ufaff')
			{
				goto IL_0046;
			}
		}
		else if (c >= '가')
		{
			if (c <= '\ud7af')
			{
				goto IL_0046;
			}
		}
		else if (c >= '⺀' && c <= '\u9fff')
		{
			goto IL_0046;
		}
		return false;
		IL_0046:
		return true;
	}

	private static bool Lit(int index, IReadOnlyList<(int Start, int End)> spans)
	{
		for (int i = 0; i < spans.Count; i++)
		{
			if (index >= spans[i].Start && index < spans[i].End)
			{
				return true;
			}
		}
		return false;
	}
}
