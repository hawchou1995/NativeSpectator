using System;

namespace ForgeUI;

internal static class CommandDock
{
	public const float Gap = 12f;

	public static void Limits(ReadOnlySpan<HudBox> obstacles, float left, float right, float bottom, float top, out float floor, out float ceiling, out int floorBy, out int ceilingBy)
	{
		floor = bottom;
		ceiling = top;
		floorBy = (ceilingBy = -1);
		for (int i = 0; i < obstacles.Length; i++)
		{
			HudBox hudBox = obstacles[i];
			if (hudBox.Width <= 0f || hudBox.Height <= 0f || hudBox.Right <= left || hudBox.Left >= right)
			{
				continue;
			}
			if (hudBox.Bottom + hudBox.Top <= 0f)
			{
				if (hudBox.Top + 12f > floor)
				{
					floor = hudBox.Top + 12f;
					floorBy = i;
				}
			}
			else if (hudBox.Bottom - 12f < ceiling)
			{
				ceiling = hudBox.Bottom - 12f;
				ceilingBy = i;
			}
		}
	}

	public static float Right(ReadOnlySpan<HudBox> obstacles, float right, float bottom, float top, float width, float height)
	{
		for (int i = 0; i < 8; i++)
		{
			Limits(obstacles, right - width, right, bottom, top, out var floor, out var ceiling, out var _, out var j);
			if (ceiling - floor >= height)
			{
				return right;
			}
			float num = right;
			ReadOnlySpan<HudBox> readOnlySpan = obstacles;
			for (j = 0; j < readOnlySpan.Length; j++)
			{
				HudBox hudBox = readOnlySpan[j];
				if (hudBox.Width > 0f && hudBox.Height > 0f && hudBox.Left < right && hudBox.Right > right - width && hudBox.Bottom < height / 2f + 12f && hudBox.Top > (0f - height) / 2f - 12f)
				{
					num = Math.Min(num, hudBox.Left - 12f);
				}
			}
			if (num >= right)
			{
				return right;
			}
			right = num;
		}
		return right;
	}

	public static float Centre(float height, float floor, float ceiling)
	{
		float num = 0f;
		if (num - height / 2f < floor)
		{
			num = floor + height / 2f;
		}
		if (num + height / 2f > ceiling)
		{
			num = Math.Max(floor + height / 2f, ceiling - height / 2f);
		}
		return num;
	}
}
