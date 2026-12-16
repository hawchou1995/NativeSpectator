namespace ForgeCore;

public static class PackItem
{
	public static bool TrySplit(string? name, out string pack, out string item)
	{
		pack = (item = "");
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		int num = name.IndexOf(':');
		if (num <= 0 || num == name.Length - 1 || name.IndexOf(':', num + 1) >= 0)
		{
			return false;
		}
		pack = name.Substring(0, num);
		item = name.Substring(num + 1);
		return true;
	}
}
