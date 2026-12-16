using System;
using System.Collections.Generic;

namespace ForgeUI;

internal static class ColumnFit
{
	public static void Widths(IReadOnlyList<float> wants, float room, float[] into)
	{
		int count = wants.Count;
		float num = Math.Max(0f, room);
		int num2 = count;
		float num3 = 0f;
		for (int i = 0; i < count; i++)
		{
			into[i] = -1f;
			num3 += wants[i];
		}
		if (num3 <= num)
		{
			for (int j = 0; j < count; j++)
			{
				into[j] = wants[j];
			}
			return;
		}
		bool flag = true;
		while (num2 > 0 && flag)
		{
			flag = false;
			float num4 = num / (float)num2;
			for (int k = 0; k < count; k++)
			{
				if (!(into[k] >= 0f) && !(wants[k] > num4))
				{
					into[k] = wants[k];
					num -= wants[k];
					num2--;
					flag = true;
				}
			}
		}
		if (num2 == 0)
		{
			return;
		}
		float num5 = num / (float)num2;
		for (int l = 0; l < count; l++)
		{
			if (into[l] < 0f)
			{
				into[l] = num5;
			}
		}
	}
}
