using System;

namespace ForgeUI;

internal static class KeyModeSet
{
	internal static KeyModes Of(KeyMode mode)
	{
		return (KeyModes)(1 << (int)mode);
	}

	internal static bool Allows(KeyModes set, KeyMode mode)
	{
		return (set & Of(mode)) != 0;
	}

	internal static bool Defers(KeyMode mode)
	{
		if ((uint)(mode - 2) <= 1u)
		{
			return true;
		}
		return false;
	}

	internal static bool HandsBack(KeyMode mode)
	{
		if (!Defers(mode))
		{
			return mode == KeyMode.Double;
		}
		return true;
	}

	internal static bool TryParse(string text, out KeyMode mode)
	{
		if (Enum.TryParse<KeyMode>(text.Trim(), ignoreCase: true, out mode))
		{
			return Enum.IsDefined(typeof(KeyMode), mode);
		}
		return false;
	}
}
