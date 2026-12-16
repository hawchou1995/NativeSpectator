using System;
using System.Runtime.CompilerServices;

namespace ForgeUI;

internal static class LobbyLayout
{
	internal const float Step = 73f;

	internal const float Gap = 18f;

	internal const float MinScale = 0.6f;

	internal const float MinGap = 6f;

	internal static float Width(LobbyWidth width, float row)
	{
		int num = width switch
		{
			LobbyWidth.Half => 2,
			LobbyWidth.Third => 3,
			_ => 1,
		};
		return (row - 18f * (float)(num - 1)) / (float)num;
	}

	internal static LobbySpots Below(HudBox button, float floor, int rows, int reserved)
	{
		if (button.Width <= 0f || button.Height <= 0f)
		{
			return default(LobbySpots);
		}
		float num = button.Bottom - floor;
		float height = button.Height;
		float num2 = 18f;
		float num3 = 1f;
		if (rows > 0 && (float)rows * (height + 18f) > num)
		{
			num2 = num / (float)rows - height;
			if (num2 < 6f)
			{
				num3 = (num / (float)rows - 6f) / height;
				num2 = 6f;
			}
			if (num3 < 0.6f)
			{
				rows = Whole(num / 73f);
				num3 = 1f;
				num2 = 18f;
			}
		}
		else
		{
			rows = Math.Max(rows, Whole(num / 73f));
		}
		float num4 = height * num3;
		float y = button.Bottom - num2 - num4 / 2f - (button.Bottom + button.Top) / 2f;
		return new LobbySpots(rows, button.Width, 0f, y, 0f - (num4 + num2), 1f, num3, reserved);
	}

	internal static LobbySpots Spots(LobbyArea area, HudBox button, HudBox panel, float floor, float ceiling, float rightEdge)
	{
		if (button.Width <= 0f || button.Height <= 0f)
		{
			return default(LobbySpots);
		}
		switch (area)
		{
		case LobbyArea.Right:
		{
			float num4 = panel.Right + 18f;
			float num5 = Math.Min(1f, (rightEdge - num4) / button.Width);
			if (panel.Width <= 0f || num5 < 0.6f)
			{
				return default(LobbySpots);
			}
			float num6 = button.Height * num5;
			float num7 = 73f * num5;
			float num8 = panel.Top - num6 - floor;
			return new LobbySpots((!(num8 < 0f)) ? (Whole(num8 / num7) + 1) : 0, button.Width, num4 - button.Left * num5, panel.Top - button.Top * num5, 0f - num7, num5);
		}
		case LobbyArea.Top:
		{
			float num = panel.Top + 18f;
			float num2 = Math.Min(1f, (ceiling - 18f - num) / button.Height);
			if (panel.Width <= 0f || num2 < 0.6f)
			{
				return default(LobbySpots);
			}
			float num3 = (rightEdge - panel.Left) / num2;
			return new LobbySpots((num3 > 0f) ? 1 : 0, num3, panel.Left - button.Left * num2, num - button.Bottom * num2, 0f, num2);
		}
		default:
			return default(LobbySpots);
		}
	}

	private static int Whole(float steps)
	{
		if (steps > 0f)
		{
			if (!(steps >= 1000000f))
			{
				return (int)Math.Floor(steps);
			}
			return 1000000;
		}
		return 0;
	}

	internal unsafe static void Assign(LobbyArea[] wanted, float[] widths, int count, LobbySpots[] spots, int[] area, int[] row, float[] offset, int[] rowsUsed)
	{
		byte* intPtr = stackalloc byte[12];
		// IL initblk instruction
		Unsafe.InitBlock(intPtr, 255, 12);
		Span<int> current = new Span<int>(intPtr, 3);
		Span<float> used = stackalloc float[3];
		for (int i = 0; i < count; i++)
		{
			area[i] = -1;
			Put(i, (int)wanted[i], widths, spots, current, used, area, row, offset);
		}
		for (int j = 0; j < count; j++)
		{
			for (int k = 0; k < 3; k++)
			{
				if (area[j] >= 0)
				{
					break;
				}
				Put(j, k, widths, spots, current, used, area, row, offset);
			}
		}
		for (int l = 0; l < 3; l++)
		{
			rowsUsed[l] = current[l] + 1;
		}
	}

	private static void Put(int i, int a, float[] widths, LobbySpots[] spots, Span<int> current, Span<float> used, int[] area, int[] row, float[] offset)
	{
		float num = widths[i];
		float num2 = spots[a].Length + 0.5f;
		if (num > num2)
		{
			return;
		}
		if (current[a] >= 0 && used[a] + 18f + num <= num2)
		{
			offset[i] = used[a] + 18f;
		}
		else
		{
			if (current[a] + 1 >= spots[a].Rows)
			{
				return;
			}
			current[a]++;
			offset[i] = 0f;
		}
		used[a] = offset[i] + num;
		area[i] = a;
		row[i] = current[a];
	}
}
