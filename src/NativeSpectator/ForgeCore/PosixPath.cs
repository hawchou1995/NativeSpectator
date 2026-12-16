using System;

namespace ForgeCore;

public static class PosixPath
{
	public static string ToPosix(string value)
	{
		return value.Replace('\\', '/');
	}

	public static bool IsRelative(string path)
	{
		if (path.Length == 0 || path.IndexOf('\\') >= 0)
		{
			return false;
		}
		string[] array = path.Split('/');
		foreach (string text in array)
		{
			if (((text != null && text.Length == 0) || text == "." || text == "..") ? true : false)
			{
				return false;
			}
		}
		return true;
	}

	public static bool IsRelativeFile(string path)
	{
		if (!IsRelative(path))
		{
			return false;
		}
		foreach (char c in path)
		{
			bool flag = c < ' ';
			if (!flag)
			{
				bool flag2;
				switch (c)
				{
				case '"':
				case '*':
				case ':':
				case '<':
				case '>':
				case '?':
				case '|':
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			if (flag)
			{
				return false;
			}
		}
		string[] array = path.Split('/');
		foreach (string text in array)
		{
			char c2 = text[text.Length - 1];
			bool flag = ((c2 == ' ' || c2 == '.') ? true : false);
			if (flag || IsDeviceName(text))
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsDeviceName(string segment)
	{
		int num = segment.IndexOf('.');
		string text = ((num < 0) ? segment : segment.Substring(0, num));
		if (text.Length == 3)
		{
			if (!text.Equals("con", StringComparison.OrdinalIgnoreCase) && !text.Equals("prn", StringComparison.OrdinalIgnoreCase) && !text.Equals("aux", StringComparison.OrdinalIgnoreCase))
			{
				return text.Equals("nul", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		if (text.Length == 4)
		{
			char c = text[3];
			if (c >= '1' && c <= '9')
			{
				if (!text.StartsWith("com", StringComparison.OrdinalIgnoreCase))
				{
					return text.StartsWith("lpt", StringComparison.OrdinalIgnoreCase);
				}
				return true;
			}
		}
		return false;
	}
}
