using System;

namespace ForgeVisual;

internal static class LightSlots
{
	internal static int Pick(bool[] used, bool[] held, float[] ends, float now)
	{
		for (int i = 0; i < used.Length; i++)
		{
			if (!used[i])
			{
				return i;
			}
		}
		int result = -1;
		float num = float.MaxValue;
		for (int j = 0; j < used.Length; j++)
		{
			if (!held[j])
			{
				float num2 = ends[j] - now;
				if (num2 < num)
				{
					num = num2;
					result = j;
				}
			}
		}
		return result;
	}

	internal static float Blink(float age, float rate)
	{
		if (!(rate > 0f))
		{
			return 1f;
		}
		float num = age * rate;
		if (!(num - (float)Math.Floor(num) < 0.5f))
		{
			return 0f;
		}
		return 1f;
	}
}
