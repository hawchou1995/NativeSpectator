using System;
using System.Collections.Generic;

namespace ForgeUI;

public static class VisorMath
{
	public static readonly float[] CrackSteps = new float[3] { 0.4f, 0.2f, 0.1f };

	public static float StrutDrop(float slide)
	{
		return 0.25f * (1f - Ease.OutCubic(Ease.Clamp01(slide)));
	}

	public static float CracksFor(float armour)
	{
		int num = 0;
		float[] crackSteps = CrackSteps;
		foreach (float num2 in crackSteps)
		{
			if (armour <= num2)
			{
				num++;
			}
		}
		return (float)num / 3f;
	}

	public static float CrackLayer(float cracks, int layer)
	{
		return Ease.Clamp01(Ease.Clamp01(cracks) * 3f - (float)layer + 0.001f);
	}

	public static (float U, float V) At1080(float x, float y, float aspect)
	{
		aspect = Math.Max(0.5f, aspect);
		return (U: (aspect / 2f + (x - 960f) / 1080f) / aspect, V: 0.5f + (540f - y) / 1080f);
	}

	public static float[][] Struts(float aspect)
	{
		List<float[]> list = new List<float[]>();
		float[] array = new float[2] { 1f, -1f };
		foreach (float side in array)
		{
			Add(X(500f), 128f, X(392f), 420f);
			Add(X(392f), 420f, X(452f), 1080f);
			Add(X(500f), 128f, X(560f), 128f);
			float X(float x)
			{
				return 960f + side * (x - 960f);
			}
		}
		return list.ToArray();
		void Add(float x0, float y0, float x1, float y1)
		{
			var (num, num2) = At1080(x0, y0, aspect);
			var (num3, num4) = At1080(x1, y1, aspect);
			list.Add(new float[4] { num, num2, num3, num4 });
		}
	}

	public static float[][] Brackets(float aspect)
	{
		aspect = Math.Max(0.5f, aspect);
		List<float[]> list = new List<float[]>();
		for (int i = 0; i < 4; i++)
		{
			float num = (((i & 1) == 0) ? 1f : (-1f));
			float num2 = (((i & 2) == 0) ? 1f : (-1f));
			float num3 = ((num > 0f) ? (1f / 45f) : (aspect - 1f / 45f));
			float num4 = ((num2 > 0f) ? (1f / 45f) : (44f / 45f));
			Add(num3, num4 + num2 * (7f / 108f), num3, num4 + num2 * (1f / 90f));
			Add(num3, num4 + num2 * (1f / 90f), num3 + num * (1f / 90f), num4);
			Add(num3 + num * (1f / 90f), num4, num3 + num * (1f / 12f), num4);
		}
		return list.ToArray();
		void Add(float x0, float y0, float x1, float y1)
		{
			list.Add(new float[4]
			{
				x0 / aspect,
				y0,
				x1 / aspect,
				y1
			});
		}
	}

	public static float HeatChannel(float tint, float red, float heat)
	{
		return Ease.Lerp(tint, red, Ease.Clamp01(heat) * 0.8f);
	}
}
