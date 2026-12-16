using System;
using System.Collections.Generic;

namespace ForgeCore;

public static class RecordingNames
{
	private static readonly Dictionary<string, int> Ids = new Dictionary<string, int>(StringComparer.Ordinal);

	private static readonly List<string> Names = new List<string> { "" };

	public static int Count => Names.Count;

	internal static int Of(string? name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return 0;
		}
		if (Ids.TryGetValue(name, out var value))
		{
			return value;
		}
		value = Names.Count;
		Names.Add(name);
		Ids.Add(name, value);
		return value;
	}

	public static string Name(int id)
	{
		if ((uint)id >= (uint)Names.Count)
		{
			return "";
		}
		return Names[id];
	}
}
