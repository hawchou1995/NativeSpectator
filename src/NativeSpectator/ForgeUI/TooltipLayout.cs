using System;

namespace ForgeUI;

internal static class TooltipLayout
{
	public static (float X, float Y) Place(float anchorX, float anchorY, float anchorHalfHeight, float width, float height, float gap, float boundsX, float boundsY, float boundsHalfWidth, float boundsHalfHeight, out bool below)
	{
		float num = boundsY + boundsHalfHeight;
		float num2 = boundsY - boundsHalfHeight;
		float num3 = anchorY + anchorHalfHeight + gap + height / 2f;
		below = num3 + height / 2f > num && anchorY - anchorHalfHeight - gap - height >= num2;
		float item = (below ? (anchorY - anchorHalfHeight - gap - height / 2f) : num3);
		float num4 = boundsX - boundsHalfWidth + width / 2f;
		float num5 = boundsX + boundsHalfWidth - width / 2f;
		return (X: (num4 > num5) ? boundsX : Math.Clamp(anchorX, num4, num5), Y: item);
	}
}
