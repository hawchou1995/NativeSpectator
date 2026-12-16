using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal static class MeshCut
{
	internal static bool[] KeptBones<T>(IReadOnlyList<T?> skin, Func<T, T> owner, Func<T, T?> parent, Func<T, int> listed, bool[] worn, bool[] alignOnly, bool descendants) where T : class
	{
		bool[] array = new bool[skin.Count];
		for (int i = 0; i < skin.Count; i++)
		{
			T val = skin[i];
			if (val == null)
			{
				continue;
			}
			for (T val2 = owner(val); val2 != null; val2 = (descendants ? parent(val2) : null))
			{
				int num = listed(val2);
				if (num >= 0)
				{
					if (worn[num])
					{
						array[i] = true;
						break;
					}
					if (alignOnly[num])
					{
						break;
					}
				}
			}
		}
		return array;
	}

	internal static bool[] KeepVertices(Weights4[] weights, bool[] kept)
	{
		bool[] kept2 = kept;
		bool[] array = new bool[weights.Length];
		for (int i = 0; i < weights.Length; i++)
		{
			Weights4 weights2 = weights[i];
			float num = K(weights2.I0, weights2.W0);
			float num2 = K(weights2.I1, weights2.W1);
			float num3 = K(weights2.I2, weights2.W2);
			float num4 = K(weights2.I3, weights2.W3);
			float num5 = num + num2 + num3 + num4;
			if (!(num5 < 0.5f))
			{
				array[i] = true;
				weights2.W0 = num / num5;
				weights2.W1 = num2 / num5;
				weights2.W2 = num3 / num5;
				weights2.W3 = num4 / num5;
				weights[i] = weights2;
			}
		}
		return array;
		float K(int index, float weight)
		{
			if (index < 0 || index >= kept2.Length || !kept2[index])
			{
				return 0f;
			}
			return weight;
		}
	}

	internal static int[] KeepTriangles(int[] triangles, bool[] keep)
	{
		List<int> list = new List<int>(triangles.Length / 4);
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			int num = triangles[i];
			int num2 = triangles[i + 1];
			int num3 = triangles[i + 2];
			if (keep[num] && keep[num2] && keep[num3])
			{
				list.Add(num);
				list.Add(num2);
				list.Add(num3);
			}
		}
		return list.ToArray();
	}

	internal static int[] WithoutBackCopies(int[] triangles, float[] positions, float[] normals)
	{
		float[] positions2 = positions;
		float[] normals2 = normals;
		int[] triangles2 = triangles;
		Dictionary<(float, float, float), int> point = new Dictionary<(float, float, float), int>();
		Dictionary<(int, int, int), int> dictionary = new Dictionary<(int, int, int), int>();
		int num = triangles2.Length / 3;
		(int, int, int)[] array = new(int, int, int)[num];
		int[] array2 = new int[num];
		for (int i = 0; i < num; i++)
		{
			int num2 = triangles2[i * 3];
			int num3 = triangles2[i * 3 + 1];
			int num4 = triangles2[i * 3 + 2];
			array[i] = Key(Point(num2), Point(num3), Point(num4));
			array2[i] = Math.Min(num2, Math.Min(num3, num4));
			if (!dictionary.TryGetValue(array[i], out var value) || array2[i] < array2[value])
			{
				dictionary[array[i]] = i;
			}
		}
		List<int> list = new List<int>(triangles2.Length);
		for (int j = 0; j < num; j++)
		{
			var (a2, c2, b2) = array[j];
			if (!dictionary.TryGetValue(Key(a2, b2, c2), out var value2) || array2[value2] >= array2[j] || !(Facing(j, value2) < 0.0))
			{
				list.Add(triangles2[j * 3]);
				list.Add(triangles2[j * 3 + 1]);
				list.Add(triangles2[j * 3 + 2]);
			}
		}
		return list.ToArray();
		double Facing(int t, int u)
		{
			double num5 = 0.0;
			for (int k = 0; k < 3; k++)
			{
				double num6 = 0.0;
				double num7 = 0.0;
				for (int l = 0; l < 3; l++)
				{
					num6 += (double)normals2[triangles2[t * 3 + l] * 3 + k];
					num7 += (double)normals2[triangles2[u * 3 + l] * 3 + k];
				}
				num5 += num6 * num7;
			}
			return num5;
		}
		static (int, int, int) Key(int a, int b, int c)
		{
			if (a > b || a > c)
			{
				if (b > c)
				{
					return (c, a, b);
				}
				return (b, c, a);
			}
			return (a, b, c);
		}
		int Point(int v)
		{
			if (!point.TryGetValue((positions2[v * 3], positions2[v * 3 + 1], positions2[v * 3 + 2]), out var value3))
			{
				return point[(positions2[v * 3], positions2[v * 3 + 1], positions2[v * 3 + 2])] = point.Count;
			}
			return value3;
		}
	}
}
