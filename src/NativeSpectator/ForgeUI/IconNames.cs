using System;
using ForgeCore;

namespace ForgeUI;

internal static class IconNames
{
	public const string Game = "Game";

	public static string? CheckPack(string? pack)
	{
		object obj = PackNames.CheckPack(pack);
		if (obj == null)
		{
			if (!string.Equals(pack, "Game", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			obj = "'Game' is the game's own icon catalog";
		}
		return (string?)obj;
	}

	public static string Join(string pack, string item)
	{
		return pack + ":" + item;
	}
}
