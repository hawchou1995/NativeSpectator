using System;
using System.Collections.Generic;

namespace ForgeVisual;

public static class OutlineNormals
{
	private const float Opposite = -0.5f;

	private const float Same = 0.9999f;

	public static float[] Smooth(float[] positions, float[] normals)
	{
		int num = positions.Length / 3;
		float[] array = new float[num * 3];
		if (num == 0)
		{
			return array;
		}
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		foreach (float num4 in positions)
		{
			if (num4 < num2)
			{
				num2 = num4;
			}
			if (num4 > num3)
			{
				num3 = num4;
			}
		}
		float num5 = Math.Max((num3 - num2) * 1E-06f, 1E-07f);
		Dictionary<(long, long, long), List<int>> dictionary = new Dictionary<(long, long, long), List<int>>();
		for (int j = 0; j < num; j++)
		{
			(long, long, long) key = ((long)Math.Round(positions[j * 3] / num5), (long)Math.Round(positions[j * 3 + 1] / num5), (long)Math.Round(positions[j * 3 + 2] / num5));
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<int>(2));
			}
			value.Add(j);
		}
		List<int> list2 = new List<int>();
		foreach (List<int> value2 in dictionary.Values)
		{
			list2.Clear();
			foreach (int item in value2)
			{
				bool flag = false;
				foreach (int item2 in list2)
				{
					if (Dot(normals, item, item2) > 0.9999f)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					list2.Add(item);
				}
			}
			foreach (int item3 in value2)
			{
				float num6 = 0f;
				float num7 = 0f;
				float num8 = 0f;
				foreach (int item4 in list2)
				{
					if (!(Dot(normals, item3, item4) <= -0.5f))
					{
						float num9 = Length(normals, item4);
						num6 += normals[item4 * 3] / num9;
						num7 += normals[item4 * 3 + 1] / num9;
						num8 += normals[item4 * 3 + 2] / num9;
					}
				}
				float num10 = MathF.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
				if (num10 < 0.0001f)
				{
					float num11 = Length(normals, item3);
					float num12 = normals[item3 * 3] / num11;
					float num13 = normals[item3 * 3 + 1] / num11;
					float num14 = normals[item3 * 3 + 2] / num11;
					num10 = 1f;
					num8 = num14;
					num7 = num13;
					num6 = num12;
				}
				array[item3 * 3] = num6 / num10;
				array[item3 * 3 + 1] = num7 / num10;
				array[item3 * 3 + 2] = num8 / num10;
			}
		}
		return array;
	}

	public static float[] Encode(float[] normals, float[] tangents, float[] smooth)
	{
		int num = normals.Length / 3;
		float[] array = new float[num * 2];
		for (int i = 0; i < num; i++)
		{
			float num2 = normals[i * 3];
			float num3 = normals[i * 3 + 1];
			float num4 = normals[i * 3 + 2];
			float num5 = MathF.Sqrt(num2 * num2 + num3 * num3 + num4 * num4);
			num2 /= num5;
			num3 /= num5;
			num4 /= num5;
			float num6 = tangents[i * 4];
			float num7 = tangents[i * 4 + 1];
			float num8 = tangents[i * 4 + 2];
			float num9 = ((tangents[i * 4 + 3] < 0f) ? (-1f) : 1f);
			float num10 = num6 * num2 + num7 * num3 + num8 * num4;
			num6 -= num2 * num10;
			num7 -= num3 * num10;
			num8 -= num4 * num10;
			float num11 = MathF.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
			if (num11 < 1E-06f)
			{
				if (!(MathF.Abs(num2) < 0.9f))
				{
					float num12 = num4;
					float num13 = 0f - num2;
					num8 = num13;
					num7 = 0f;
					num6 = num12;
				}
				else
				{
					float num13 = 0f - num4;
					float num14 = num3;
					num8 = num14;
					num7 = num13;
					num6 = 0f;
				}
				num11 = MathF.Sqrt(num6 * num6 + num7 * num7 + num8 * num8);
			}
			num6 /= num11;
			num7 /= num11;
			num8 /= num11;
			float num15 = (num3 * num8 - num4 * num7) * num9;
			float num16 = (num4 * num6 - num2 * num8) * num9;
			float num17 = (num2 * num7 - num3 * num6) * num9;
			float num18 = smooth[i * 3];
			float num19 = smooth[i * 3 + 1];
			float num20 = smooth[i * 3 + 2];
			ref float reference = ref array[i * 2];
			ref float reference2 = ref array[i * 2 + 1];
			(float, float) tuple = Octahedral(num18 * num6 + num19 * num7 + num20 * num8, num18 * num15 + num19 * num16 + num20 * num17, num18 * num2 + num19 * num3 + num20 * num4);
			reference = tuple.Item1;
			reference2 = tuple.Item2;
		}
		return array;
	}

	public static (float X, float Y) Octahedral(float x, float y, float z)
	{
		float num = MathF.Abs(x) + MathF.Abs(y) + MathF.Abs(z);
		x /= num;
		y /= num;
		z /= num;
		if (!(z >= 0f))
		{
			return (X: (1f - MathF.Abs(y)) * ((x >= 0f) ? 1f : (-1f)), Y: (1f - MathF.Abs(x)) * ((y >= 0f) ? 1f : (-1f)));
		}
		return (X: x, Y: y);
	}

	public static (float X, float Y, float Z) FromOctahedral(float u, float v)
	{
		float num = v;
		float num2 = 1f - MathF.Abs(u) - MathF.Abs(v);
		float num3 = Math.Clamp(0f - num2, 0f, 1f);
		float num4 = u + ((u >= 0f) ? (0f - num3) : num3);
		num += ((num >= 0f) ? (0f - num3) : num3);
		float num5 = MathF.Sqrt(num4 * num4 + num * num + num2 * num2);
		return (X: num4 / num5, Y: num / num5, Z: num2 / num5);
	}

	private static float Length(float[] n, int a)
	{
		return MathF.Sqrt(n[a * 3] * n[a * 3] + n[a * 3 + 1] * n[a * 3 + 1] + n[a * 3 + 2] * n[a * 3 + 2]);
	}

	private static float Dot(float[] n, int a, int b)
	{
		return (n[a * 3] * n[b * 3] + n[a * 3 + 1] * n[b * 3 + 1] + n[a * 3 + 2] * n[b * 3 + 2]) / (Length(n, a) * Length(n, b));
	}
}
