using UnityEngine;

namespace ForgeReplay;

internal static class ReplayPlate
{
	internal static readonly Color Back = Hex(659218);

	internal static readonly Color Line = Hex(8758711);

	private static Color Hex(int rgb)
	{
		return new Color((float)((rgb >> 16) & 0xFF) / 255f, (float)((rgb >> 8) & 0xFF) / 255f, (float)(rgb & 0xFF) / 255f, 1f);
	}
}
