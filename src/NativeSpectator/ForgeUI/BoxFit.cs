using System;

namespace ForgeUI;

internal static class BoxFit
{
	internal static (float Scale, float X, float Y) Fit(HudBox block, HudBox room)
	{
		if (block.Width <= 0f || block.Height <= 0f || room.Width <= 0f || room.Height <= 0f)
		{
			return (Scale: 1f, X: 0f, Y: 0f);
		}
		float num = Math.Min(1f, Math.Min(room.Width / block.Width, room.Height / block.Height));
		return (Scale: num, X: Into(block.Left * num, block.Right * num, room.Left, room.Right), Y: Into(block.Bottom * num, block.Top * num, room.Bottom, room.Top));
	}

	private static float Into(float low, float high, float from, float to)
	{
		if (!(low < from))
		{
			if (!(high > to))
			{
				return 0f;
			}
			return to - high;
		}
		return from - low;
	}
}
