using System;

namespace ForgeUI;

public static class ScreenMath
{
	public static float Span(int flow, float size)
	{
		if (flow >= 0)
		{
			if (flow <= 0)
			{
				return (0f - size) / 2f;
			}
			return 0f;
		}
		return 0f - size;
	}

	public static (float X, float Y) ViewportToHud(float viewportX, float viewportY, float halfWidth, float halfHeight)
	{
		return (X: (viewportX - 0.5f) * 2f * halfWidth, Y: (viewportY - 0.5f) * 2f * halfHeight);
	}

	public static bool EdgeMarker(float x, float y, bool behind, float halfWidth, float halfHeight, float inset, out float markerX, out float markerY, out float angle)
	{
		float num = Math.Max(1f, halfWidth - inset);
		float num2 = Math.Max(1f, halfHeight - inset);
		if (!behind && Math.Abs(x) <= num && Math.Abs(y) <= num2)
		{
			markerX = x;
			markerY = y;
			angle = 90f;
			return true;
		}
		float num3 = (behind ? (0f - x) : x);
		float num4 = (behind ? (0f - y) : y);
		if (Math.Abs(num3) < 0.001f && Math.Abs(num4) < 0.001f)
		{
			num3 = 0f;
			num4 = (behind ? (-1f) : 1f);
		}
		float num5 = 1f / Math.Max(Math.Abs(num3) / num, Math.Abs(num4) / num2);
		markerX = num3 * num5;
		markerY = num4 * num5;
		angle = MathF.Atan2(num4, num3) * 57.29578f;
		return false;
	}
}
