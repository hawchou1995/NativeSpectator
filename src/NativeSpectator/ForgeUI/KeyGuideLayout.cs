using System;
using System.Collections.Generic;

namespace ForgeUI;

internal static class KeyGuideLayout
{
	public static int[] Columns(IReadOnlyList<float> heights, float gap, float maxHeight, int maxColumns, out float height)
	{
		int count = heights.Count;
		int[] array = new int[count];
		height = 0f;
		if (count == 0)
		{
			return array;
		}
		maxColumns = Math.Clamp(maxColumns, 1, count);
		int k = maxColumns;
		for (int i = 1; i <= maxColumns; i++)
		{
			if (Level(heights, gap, i) <= maxHeight)
			{
				k = i;
				break;
			}
		}
		height = Level(heights, gap, k);
		int num = 0;
		float num2 = 0f;
		for (int j = 0; j < count; j++)
		{
			if (num2 > 0f && num2 + gap + heights[j] > height)
			{
				num++;
				num2 = 0f;
			}
			array[j] = num;
			num2 += ((num2 > 0f) ? gap : 0f) + heights[j];
		}
		return array;
	}

	private static float Level(IReadOnlyList<float> heights, float gap, int k)
	{
		float num = float.MaxValue;
		for (int i = 0; i < heights.Count; i++)
		{
			float num2 = 0f;
			for (int j = i; j < heights.Count; j++)
			{
				num2 += ((j > i) ? gap : 0f) + heights[j];
				if (num2 < num && Holds(heights, gap, k, num2))
				{
					num = num2;
				}
			}
		}
		return num;
	}

	private static bool Holds(IReadOnlyList<float> heights, float gap, int k, float limit)
	{
		int num = 1;
		float num2 = 0f;
		foreach (float height in heights)
		{
			if (height > limit)
			{
				return false;
			}
			if (num2 > 0f && num2 + gap + height > limit)
			{
				num++;
				num2 = 0f;
			}
			num2 += ((num2 > 0f) ? gap : 0f) + height;
		}
		return num <= k;
	}
}
