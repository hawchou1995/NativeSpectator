namespace ForgeUI;

internal static class ModIds
{
	public const char Separator = '/';

	public static string? Problem(string? part, string what)
	{
		if (string.IsNullOrEmpty(part))
		{
			return "the " + what + " is empty";
		}
		if (part.Length > 64)
		{
			return "the " + what + " '" + part + "' is longer than 64 characters";
		}
		foreach (char c in part)
		{
			if (char.IsWhiteSpace(c) || char.IsControl(c) || c == '/')
			{
				return "the " + what + " '" + part + "' contains a space, a control character or '/'";
			}
		}
		return null;
	}

	public static string Join(string mod, string name)
	{
		return mod + "/" + name;
	}

	public static (string Mod, string Name) Split(string id)
	{
		int num = id.IndexOf('/');
		if (num >= 0)
		{
			return (Mod: id.Substring(0, num), Name: id.Substring(num + 1));
		}
		return (Mod: "", Name: id);
	}
}
