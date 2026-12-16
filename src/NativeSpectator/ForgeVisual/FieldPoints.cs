using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal static class FieldPoints
{
	internal static float[] Disc(float radius, float spacing, int cap)
	{
		if (!(radius > 0f) || !(spacing > 0f) || cap < 1)
		{
			return new float[2];
		}
		float num = Math.Max(spacing, (float)Math.Sqrt(Math.PI * (double)radius * (double)radius / (0.866 * (double)cap)));
		int num2 = (int)(radius / (num * 0.866f)) + 1;
		int num3 = (int)(radius / num) + 1;
		List<(float, float, float)> list = new List<(float, float, float)>();
		for (int i = -num2; i <= num2; i++)
		{
			for (int j = -num3 - 1; j <= num3 + 1; j++)
			{
				float num4 = ((float)j + (float)(i & 1) * 0.5f) * num;
				float num5 = (float)i * num * 0.866f;
				float num6 = num4 * num4 + num5 * num5;
				if (num6 <= radius * radius)
				{
					list.Add((num6, num4, num5));
				}
			}
		}
		list.Sort(((float D, float X, float Z) a, (float D, float X, float Z) b) => a.D.CompareTo(b.D));
		int num7 = Math.Min(cap, list.Count);
		float[] array = new float[num7 * 2];
		for (int k = 0; k < num7; k++)
		{
			array[k * 2] = list[k].Item2;
			array[k * 2 + 1] = list[k].Item3;
		}
		return array;
	}
}
