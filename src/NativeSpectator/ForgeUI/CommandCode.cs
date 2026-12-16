using System.Collections.Generic;

namespace ForgeUI;

internal static class CommandCode
{
	public static bool StartsWith<T>(IReadOnlyList<T> code, IReadOnlyList<T> typed)
	{
		if (typed.Count > code.Count)
		{
			return false;
		}
		EqualityComparer<T> @default = EqualityComparer<T>.Default;
		for (int i = 0; i < typed.Count; i++)
		{
			if (!@default.Equals(code[i], typed[i]))
			{
				return false;
			}
		}
		return true;
	}
}
