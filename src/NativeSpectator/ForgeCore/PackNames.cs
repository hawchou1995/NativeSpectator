namespace ForgeCore;

internal static class PackNames
{
	internal static string? CheckPack(string? pack)
	{
		if (string.IsNullOrEmpty(pack))
		{
			return "the pack name is empty";
		}
		foreach (char c in pack)
		{
			if (!IsNameChar(c) || c == '.')
			{
				return "the pack name '" + pack + "' may only hold letters, digits, '_' and '-'";
			}
		}
		return null;
	}

	internal static string? CheckItem(string? item, string noun)
	{
		if (string.IsNullOrEmpty(item))
		{
			return "the " + noun + " name is empty";
		}
		for (int i = 0; i < item.Length; i++)
		{
			if (!IsNameChar(item[i]))
			{
				return "the " + noun + " name '" + item + "' may only hold letters, digits, '_', '-' and '.'";
			}
		}
		return null;
	}

	internal static bool TrySplit(string? name, string noun, out string pack, out string item, out string? why)
	{
		if (!PackItem.TrySplit(name, out pack, out item))
		{
			why = (string.IsNullOrEmpty(name) ? ("the " + noun + " name is empty") : ("'" + name + "' is not Pack:item"));
			return false;
		}
		why = CheckItem(item, noun) ?? CheckPack(pack);
		return why == null;
	}

	private static bool IsNameChar(char c)
	{
		switch (c)
		{
		case '-':
		case '.':
		case '0':
		case '1':
		case '2':
		case '3':
		case '4':
		case '5':
		case '6':
		case '7':
		case '8':
		case '9':
		case 'A':
		case 'B':
		case 'C':
		case 'D':
		case 'E':
		case 'F':
		case 'G':
		case 'H':
		case 'I':
		case 'J':
		case 'K':
		case 'L':
		case 'M':
		case 'N':
		case 'O':
		case 'P':
		case 'Q':
		case 'R':
		case 'S':
		case 'T':
		case 'U':
		case 'V':
		case 'W':
		case 'X':
		case 'Y':
		case 'Z':
		case '_':
		case 'a':
		case 'b':
		case 'c':
		case 'd':
		case 'e':
		case 'f':
		case 'g':
		case 'h':
		case 'i':
		case 'j':
		case 'k':
		case 'l':
		case 'm':
		case 'n':
		case 'o':
		case 'p':
		case 'q':
		case 'r':
		case 's':
		case 't':
		case 'u':
		case 'v':
		case 'w':
		case 'x':
		case 'y':
		case 'z':
			return true;
		default:
			return false;
		}
	}
}
