using UnityEngine;

namespace ForgeCore;

public static class Colours
{
	public static Color FromRgb(uint rgb)
	{
		return new Color((float)((rgb >> 16) & 0xFFu) / 255f, (float)((rgb >> 8) & 0xFFu) / 255f, (float)(rgb & 0xFFu) / 255f, 1f);
	}
}
