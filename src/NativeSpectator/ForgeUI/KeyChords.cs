using System;

namespace ForgeUI;

internal static class KeyChords
{
	internal static KeyMods ModOf(string key)
	{
		switch (key)
		{
		case "LeftControl":
		case "RightControl":
			return KeyMods.Ctrl;
		case "LeftShift":
		case "RightShift":
			return KeyMods.Shift;
		case "LeftAlt":
		case "RightAlt":
		case "AltGr":
			return KeyMods.Alt;
		default:
			return KeyMods.None;
		}
	}

	internal static KeyMods ParseMod(string text)
	{
		if (text.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || text.Equals("Control", StringComparison.OrdinalIgnoreCase))
		{
			return KeyMods.Ctrl;
		}
		if (text.Equals("Shift", StringComparison.OrdinalIgnoreCase))
		{
			return KeyMods.Shift;
		}
		if (text.Equals("Alt", StringComparison.OrdinalIgnoreCase))
		{
			return KeyMods.Alt;
		}
		return KeyMods.None;
	}
}
