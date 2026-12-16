using System;
using System.Collections.Generic;
using System.Text;

namespace ForgeUI;

public static class PlayerName
{
	private static readonly HashSet<string> Names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "black", "blue", "green", "orange", "purple", "red", "white", "yellow" };

	public static string Plain(string? name)
	{
		return RichText.StripTags(name);
	}

	public static string Rich(string? name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return "";
		}
		if (name.IndexOf('<') < 0)
		{
			return name;
		}
		StringBuilder b = new StringBuilder(name.Length + 16);
		StringBuilder run = new StringBuilder(name.Length);
		int open = 0;
		Walk(name, run, delegate(bool closing, string tag)
		{
			if (IsColourTag(tag))
			{
				if (run.Length > 0)
				{
					b.Append(RichText.Plain(run.ToString()));
					run.Clear();
				}
				if (closing)
				{
					if (open > 0)
					{
						b.Append("</color>");
						open--;
					}
				}
				else
				{
					string text = ColourOf(tag);
					if (text != null)
					{
						b.Append("<color=").Append(text).Append('>');
						open++;
					}
				}
			}
		});
		if (run.Length > 0)
		{
			b.Append(RichText.Plain(run.ToString()));
		}
		for (; open > 0; open--)
		{
			b.Append("</color>");
		}
		return b.ToString();
	}

	public static string? Colour(string? name)
	{
		if (string.IsNullOrEmpty(name) || name.IndexOf('<') < 0)
		{
			return null;
		}
		string found = null;
		Walk(name, null, delegate(bool closing, string tag)
		{
			if (found == null && !closing && IsColourTag(tag))
			{
				found = ColourOf(tag);
			}
		});
		return found;
	}

	private static void Walk(string text, StringBuilder? run, Action<bool, string> onTag)
	{
		for (int i = 0; i < text.Length; i++)
		{
			if (RichText.TagAt(text, i, out var closing, out var start, out var end))
			{
				onTag(closing, text.Substring(start, end - start));
				i = end;
			}
			else
			{
				run?.Append(text[i]);
			}
		}
	}

	private static bool IsColourTag(string tag)
	{
		if (tag.Length > 0)
		{
			if (tag[0] != '#')
			{
				return tag.StartsWith("color", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}
		return false;
	}

	private static string? ColourOf(string tag)
	{
		object obj;
		if (tag[0] != '#')
		{
			int num = tag.IndexOf('=');
			obj = ((num > 0) ? tag.Substring(num + 1) : "");
		}
		else
		{
			obj = tag;
		}
		string text = (string)obj;
		text = text.Trim().Trim('"', '\'');
		if (text.Length == 0)
		{
			return null;
		}
		if (text[0] != '#')
		{
			if (!Names.Contains(text))
			{
				return null;
			}
			return text.ToLowerInvariant();
		}
		string text2 = text.Substring(1);
		bool flag;
		switch (text2.Length)
		{
		case 3:
		case 4:
		case 6:
		case 8:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return null;
		}
		string text3 = text2;
		for (int i = 0; i < text3.Length; i++)
		{
			if (!Uri.IsHexDigit(text3[i]))
			{
				return null;
			}
		}
		return "#" + text2.ToUpperInvariant();
	}
}
