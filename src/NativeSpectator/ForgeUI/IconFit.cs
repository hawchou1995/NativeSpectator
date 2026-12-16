using System;

namespace ForgeUI;

internal static class IconFit
{
	internal static (float Width, float Height) Fit(float cellWidth, float cellHeight, float spriteWidth, float spriteHeight)
	{
		if (cellWidth <= 0f || cellHeight <= 0f || spriteWidth <= 0f || spriteHeight <= 0f)
		{
			return (Width: 0f, Height: 0f);
		}
		float num = Math.Min(cellWidth / spriteWidth, cellHeight / spriteHeight);
		return (Width: spriteWidth * num, Height: spriteHeight * num);
	}
}
