using System;

namespace ForgeUI;

internal static class ScreenPatterns
{
	public static float EdgeFlash(int x, int y, int w, int h)
	{
		float num = Math.Max(2f, (float)h * 0.05f);
		float val = (float)h * 0.3f;
		float num2 = Math.Min(y, val);
		if ((float)x < num2 || (float)x > (float)(w - 1) - num2)
		{
			return 0f;
		}
		if ((float)y < num)
		{
			return 1f;
		}
		float num3 = Ease.Clamp01(((float)y - num) / Math.Max(1f, (float)h - num));
		float num4 = (1f - num3) * (1f - num3);
		float u = (float)x / (float)w;
		float v = (float)y / (float)h;
		float num5 = Scratches(u, v);
		float num6 = ((y % 3 == 0) ? 0.7f : 1f);
		return num4 * (0.35f + 0.65f * num5) * num6;
	}

	public static float Scratches(float u, float v)
	{
		float num = 0f;
		for (int i = 0; i < 3; i++)
		{
			float num2 = (u * 0.8f + v * 0.6f) * (14f + (float)i * 9f) + (float)i * 1.7f;
			float num3 = MathF.Floor(num2);
			float num4 = Hash(num3 * 7.1f + (float)i * 13.3f);
			float num5 = Hash(num3 * 3.7f + (float)i) * 1.4f - 0.2f;
			float num6 = ((MathF.Abs(u * 0.6f - v * 0.8f - num5) < 0.12f + 0.1f * num4) ? 1f : 0f);
			float num7 = 1f - Ease.Clamp01(MathF.Abs(num2 - num3 - 0.5f) / (0.06f + 0.06f * num4));
			num = MathF.Max(num, num7 * num6 * (0.5f + 0.5f * num4));
		}
		return num;
	}

	public static float CentreClear(float u, float v)
	{
		float num = (u - 0.5f) * 2f;
		float num2 = (v - 0.5f) * 2f;
		return Ease.Smoothstep((MathF.Sqrt(num * num + num2 * num2) - 0.4f) / 0.3f);
	}

	public static float CrackLayer(float u, float v, int layer)
	{
		float num = 1f - u;
		float num2 = MathF.Sqrt(num * num + v * v) / 1.4142135f;
		return Ease.Clamp01((num2 - layer switch
		{
			1 => 0.38f,
			0 => -1f,
			_ => 0.68f,
		}) / 0.04f + 0.5f) * Ease.Clamp01((layer switch
		{
			1 => 0.68f,
			0 => 0.38f,
			_ => 2f,
		} - num2) / 0.04f + 0.5f);
	}

	public static float Interference(float u, float v, int row)
	{
		int num = row / 3;
		float num2 = ((row % 3 == 0) ? (0.35f + 0.65f * Hash(num)) : 0f);
		float num3 = ((Hash(num / 7 + 500) > 0.8f) ? 1f : 0.5f);
		return num2 * num3 * CentreClear(u, v);
	}

	public static float GlowBand(float v)
	{
		float num = Ease.Clamp01((MathF.Abs(v - 0.5f) * 2f - 0.33f) / 0.67f);
		return (1f - num) * (1f - num);
	}

	public static float GlowRing(float u, float v)
	{
		float num = (u - 0.5f) * 2f;
		float num2 = (v - 0.5f) * 2f;
		float num3 = Ease.Clamp01(MathF.Abs(MathF.Sqrt(num * num + num2 * num2) - 0.78f) / 0.22f);
		return (1f - num3) * (1f - num3);
	}

	public static float GlowBlob(float u, float v)
	{
		float num = MathF.Abs(u - 0.5f) * 2f;
		float num2 = MathF.Abs(v - 0.5f) * 2f;
		float num3 = Ease.Clamp01(MathF.Max(num, num2) * 0.6f + MathF.Sqrt(num * num + num2 * num2) * 0.4f);
		return (1f - num3) * (1f - num3);
	}

	private static float Hash(float n)
	{
		float num = MathF.Sin(n * 12.9898f + 78.233f) * 43758.547f;
		return num - MathF.Floor(num);
	}
}
