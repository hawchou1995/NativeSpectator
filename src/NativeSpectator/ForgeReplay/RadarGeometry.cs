using System;

namespace ForgeReplay;

internal static class RadarGeometry
{
	internal static (float X, float Y) Axis(int axis, int axes)
	{
		float x = (float)Math.PI / 2f - (float)Math.PI * 2f * (float)axis / (float)axes;
		return (X: MathF.Cos(x), Y: MathF.Sin(x));
	}

	internal static (float X, float Y)[] Corners(ReadOnlySpan<float> scores)
	{
		int num = 0;
		ReadOnlySpan<float> readOnlySpan = scores;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (!float.IsNaN(readOnlySpan[i]))
			{
				num++;
			}
		}
		(float, float)[] array = new(float, float)[num];
		int num2 = 0;
		for (int j = 0; j < scores.Length; j++)
		{
			if (!float.IsNaN(scores[j]))
			{
				(float X, float Y) tuple = Axis(j, scores.Length);
				float item = tuple.X;
				float item2 = tuple.Y;
				float num3 = Math.Clamp(scores[j], 0f, 1f);
				array[num2++] = (item * num3, item2 * num3);
			}
		}
		return array;
	}

	internal static byte[] Fill((float X, float Y)[] corners, int size)
	{
		byte[] array = new byte[size * size];
		if (corners.Length < 3)
		{
			return array;
		}
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				int num = 0;
				for (int k = 0; k < 3; k++)
				{
					for (int l = 0; l < 3; l++)
					{
						if (Inside(corners, (X: ((float)j + ((float)l + 0.5f) / 3f) / (float)size * 2f - 1f, Y: ((float)i + ((float)k + 0.5f) / 3f) / (float)size * 2f - 1f)))
						{
							num++;
						}
					}
				}
				array[i * size + j] = (byte)(255 * num / 9);
			}
		}
		return array;
	}

	private static bool Inside((float X, float Y)[] polygon, (float X, float Y) p)
	{
		bool flag = false;
		int num = 0;
		int num2 = polygon.Length - 1;
		while (num < polygon.Length)
		{
			if (polygon[num].Y > p.Y != polygon[num2].Y > p.Y && p.X < (polygon[num2].X - polygon[num].X) * (p.Y - polygon[num].Y) / (polygon[num2].Y - polygon[num].Y) + polygon[num].X)
			{
				flag = !flag;
			}
			num2 = num++;
		}
		return flag;
	}
}
