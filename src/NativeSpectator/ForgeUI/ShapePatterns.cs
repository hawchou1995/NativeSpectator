using System;

namespace ForgeUI;

internal static class ShapePatterns
{
	public const int Size = 64;

	public const int Border = 16;

	public const float Line = 2f;

	public const int GlowSize = 64;

	public const int GlowBorder = 28;

	public const int GlowEdge = 14;

	private const float Sqrt2 = 1.4142135f;

	public const int InfinityWidth = 96;

	public const int InfinityHeight = 48;

	public static float ChamferDistance(float x, float y)
	{
		return Math.Min(Math.Min(Math.Min(Math.Min(x, 64f - x), Math.Min(y, 64f - y)), (x + (64f - y) - 16f) / 1.4142135f), (64f - x + y - 16f) / 1.4142135f);
	}

	public static float ChamferFill(float x, float y)
	{
		return Cover(ChamferDistance(x, y));
	}

	public static float ChamferLine(float x, float y)
	{
		float num = ChamferDistance(x, y);
		return Math.Clamp(Cover(num) - Cover(num - 2f), 0f, 1f);
	}

	public static float SkewFill(float x, float y)
	{
		float num = y / 64f * 16f;
		float val = x - num;
		float val2 = 48f + num - x;
		return Cover(Math.Min(val, val2));
	}

	private static float GlowOutside(float x, float y)
	{
		float num = Math.Max(14f - x, x - 50f);
		float num2 = Math.Max(14f - y, y - 50f);
		if (num <= 0f && num2 <= 0f)
		{
			return Math.Max(num, num2);
		}
		return MathF.Sqrt(Math.Max(num, 0f) * Math.Max(num, 0f) + Math.Max(num2, 0f) * Math.Max(num2, 0f));
	}

	public static float GlowFill(float x, float y)
	{
		float num = GlowOutside(x, y);
		if (!(num <= 0f))
		{
			return Falloff(num);
		}
		return 1f;
	}

	public static float GlowRing(float x, float y)
	{
		return Falloff(Math.Abs(GlowOutside(x, y)));
	}

	private static float Falloff(float d)
	{
		float num = d / 14f;
		if (!(num >= 1f))
		{
			return MathF.Exp(-4f * num * num) * (1f - num);
		}
		return 0f;
	}

	public static float Infinity(float x, float y)
	{
		float num = 40.32f;
		float num2 = x - 48f;
		float num3 = y - 24f;
		float num4 = num2 * num2 + num3 * num3;
		float value = num4 * num4 - num * num * (num2 * num2 - num3 * num3);
		float num5 = 4f * num2 * num4 - 2f * num * num * num2;
		float num6 = 4f * num3 * num4 + 2f * num * num * num3;
		float num7 = MathF.Sqrt(num5 * num5 + num6 * num6);
		float num8 = ((num7 < 0.001f) ? MathF.Sqrt(num4) : (Math.Abs(value) / num7));
		return Cover(2.6666667f - num8);
	}

	private static float Cover(float d)
	{
		return Math.Clamp(d + 0.5f, 0f, 1f);
	}
}
