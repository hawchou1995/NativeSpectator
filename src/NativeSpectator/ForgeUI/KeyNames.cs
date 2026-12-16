using System;
using System.Text;

namespace ForgeUI;

internal static class KeyNames
{
	internal static string Readable(string key)
	{
		switch (key)
		{
		case "UpArrow":
			return "↑";
		case "DownArrow":
			return "↓";
		case "LeftArrow":
			return "←";
		case "RightArrow":
			return "→";
		case "Return":
			return "Enter";
		case "Escape":
			return "Esc";
		case "LeftControl":
			return "Left Ctrl";
		case "RightControl":
			return "Right Ctrl";
		case "LeftBracket":
			return "[";
		case "RightBracket":
			return "]";
		case "Comma":
			return ",";
		case "Period":
			return ".";
		case "Slash":
			return "/";
		case "Backslash":
			return "\\";
		case "Semicolon":
			return ";";
		case "Quote":
			return "'";
		case "BackQuote":
			return "`";
		case "Minus":
			return "-";
		case "Equals":
			return "=";
		default:
			if (key.Length == 6 && key.StartsWith("Alpha", StringComparison.Ordinal) && char.IsDigit(key[5]))
			{
				return key.Substring(5);
			}
			return Words(key);
		}
	}

	internal static string Words(string name)
	{
		StringBuilder stringBuilder = new StringBuilder(name.Length + 4);
		for (int i = 0; i < name.Length; i++)
		{
			char c = name[i];
			if (i > 0 && char.IsLower(name[i - 1]) && (char.IsUpper(c) || char.IsDigit(c)))
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(c);
		}
		return stringBuilder.ToString();
	}
}
