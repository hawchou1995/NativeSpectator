using System;

namespace ForgeUI;

public static class GaugeMath
{
	public const float FlashSeconds = 0.6f;

	public static float Segment(float value, int index, int count)
	{
		if (count < 1)
		{
			count = 1;
		}
		return Ease.Clamp01(Ease.Clamp01(value) * (float)count - (float)index);
	}

	public static float CriticalAlpha(MeterPulse mode, float since, float now)
	{
		if (since < 0f)
		{
			return 1f;
		}
		return mode switch
		{
			MeterPulse.Pulse => 0.55f + 0.45f * Ease.Pulse(now, 2.5f),
			MeterPulse.FlashThenSteady => (since < 0.6f) ? (0.35f + 0.65f * Ease.Blink(since, 6f)) : 1f,
			_ => 1f,
		};
	}

	public static float ArcAngle(ArcSide side, float sweep, float t)
	{
		float num = Math.Clamp(sweep, 1f, 180f) / 2f;
		float num2 = 0f - num + Ease.Clamp01(t) * 2f * num;
		if (side != ArcSide.Right)
		{
			return 180f - num2;
		}
		return num2;
	}

	public static float Refill(float from, float progress)
	{
		return Ease.Lerp(Ease.Clamp01(from), 1f, Ease.OutCubic(progress));
	}

	public static int DamageBand(float damage)
	{
		if (!(damage < 0.34f))
		{
			if (!(damage < 0.67f))
			{
				return 2;
			}
			return 1;
		}
		return 0;
	}

	public static float Droop(float t, float curve)
	{
		float num = 2f * Ease.Clamp01(t) - 1f;
		return curve * num * num;
	}

	public static HudBox ArcExtent(ArcSide side, float radius, float sweep, float thickness, float readoutWidth, float labelWidth)
	{
		float num = ((side == ArcSide.Right) ? 1f : (-1f));
		float num2 = radius + thickness / 2f;
		float num3 = radius - thickness - 5f - thickness / 2f;
		float near = float.MaxValue;
		float far = float.MinValue;
		float low = float.MaxValue;
		float high = float.MinValue;
		for (int i = 0; i <= 8; i++)
		{
			float x2 = ArcAngle(side, sweep, (float)i / 8f) * (float)Math.PI / 180f;
			Add(MathF.Cos(x2) * num2, MathF.Sin(x2) * num2);
			Add(MathF.Cos(x2) * num3, MathF.Sin(x2) * num3);
		}
		float x3 = (ArcAngle(side, sweep, 0f) - num * 6f) * (float)Math.PI / 180f;
		float num4 = MathF.Cos(x3) * (radius + 12f);
		float num5 = MathF.Sin(x3) * (radius + 12f);
		Add(num4, num5 - 9f);
		Add(num4 + num * readoutWidth, num5 + 9f);
		float x4 = (ArcAngle(side, sweep, 1f) + num * 7f) * (float)Math.PI / 180f;
		float num6 = MathF.Cos(x4) * (radius + 10f);
		float num7 = MathF.Sin(x4) * (radius + 10f);
		Add(num6 - 7f, num7 - 7f);
		Add(num6 + 7f, num7 + 7f);
		if (labelWidth > 0f)
		{
			Add(num * (radius + 16f), -7f);
			Add(num * (radius + 16f + labelWidth), 7f);
		}
		return new HudBox(near, low, far, high);
		void Add(float x, float y)
		{
			near = Math.Min(near, x);
			far = Math.Max(far, x);
			low = Math.Min(low, y);
			high = Math.Max(high, y);
		}
	}

	public static int ArcCells(int cells, int maxCells)
	{
		if (cells > 0)
		{
			if (maxCells <= 0 || cells <= maxCells)
			{
				return cells;
			}
			return maxCells;
		}
		return 0;
	}

	public static int CellState(float value, float warnBelow)
	{
		if (!(value <= 0f))
		{
			return (value < warnBelow) ? 1 : 0;
		}
		return 2;
	}

	public static float DistanceFade(float distance, float start, float end)
	{
		if (end <= 0f || end <= start)
		{
			return 1f;
		}
		return 1f - Ease.Clamp01((distance - start) / (end - start));
	}
}
