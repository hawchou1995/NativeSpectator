using System;
using ForgeCore;

namespace ForgeVisual;

internal static class VisualNames
{
	internal const string Game = "Game";

	internal const string Forge = "Forge";

	internal static string? CheckPack(string? pack, bool builtIn = false)
	{
		string text = PackNames.CheckPack(pack);
		if (text != null)
		{
			return text;
		}
		if (string.Equals(pack, "Game", StringComparison.OrdinalIgnoreCase))
		{
			return "'Game' is the game's own catalog";
		}
		if (!builtIn && string.Equals(pack, "Forge", StringComparison.OrdinalIgnoreCase))
		{
			return "'Forge' is this library's own namespace";
		}
		return null;
	}

	internal static string? CheckItem(string? item)
	{
		return PackNames.CheckItem(item, "item");
	}

	internal static string Join(string pack, string item)
	{
		return pack + ":" + item;
	}

	internal static bool TrySplit(string? name, out string pack, out string item, out string? why)
	{
		return PackNames.TrySplit(name, "item", out pack, out item, out why);
	}
}
