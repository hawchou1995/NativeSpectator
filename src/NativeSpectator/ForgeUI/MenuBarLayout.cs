using System;
using System.Collections.Generic;

namespace ForgeUI;

internal static class MenuBarLayout
{
	internal static float?[] Place(float start, float spacing, IReadOnlyList<float> widths, float limit)
	{
		float?[] array = new float?[widths.Count];
		float num = start;
		for (int i = 0; i < widths.Count && !(num + widths[i] > limit); i++)
		{
			array[i] = num;
			num += Math.Max(widths[i], spacing);
		}
		return array;
	}
}
