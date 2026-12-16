using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal static class Missing
{
	private static readonly HashSet<(string Kind, string? Name)> Reported = new HashSet<(string, string)>();

	internal static bool First(string kind, string? name)
	{
		return Reported.Add((kind, name));
	}

	internal static string Why(string? name, Func<string, bool> packKnown, string kind)
	{
		if (!VisualNames.TrySplit(name, out string pack, out string _, out string why))
		{
			return why;
		}
		if (!packKnown(pack))
		{
			return "no pack " + pack + " is registered (is the mod that owns it installed?)";
		}
		return "pack " + pack + " has no " + kind + " '" + name + "'";
	}
}
