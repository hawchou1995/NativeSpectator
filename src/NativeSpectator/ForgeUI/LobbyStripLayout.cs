using System;

namespace ForgeUI;

internal static class LobbyStripLayout
{
	internal const float Gap = 8f;

	internal static float CellWidth(float width, int count)
	{
		if (count > 0)
		{
			return Math.Max(0f, (width - 8f * (float)(count - 1)) / (float)count);
		}
		return 0f;
	}

	internal static float CellCentre(float left, float cellWidth, int index)
	{
		return left + cellWidth / 2f + (float)index * (cellWidth + 8f);
	}
}
