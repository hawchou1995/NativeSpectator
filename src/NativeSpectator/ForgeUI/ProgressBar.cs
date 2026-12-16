using System;

namespace ForgeUI;

internal static class ProgressBar
{
	public const float FlashSeconds = 0.15f;

	public const float FoldSeconds = 0.25f;

	public const float SweepSeconds = 1.1f;

	public const int MaxShapes = 20;

	private const int Ticks = 10;

	public static readonly HudColour Track = new HudColour(0.039f, 0.047f, 0.051f, 0.62f);

	public static readonly HudColour Tick = new HudColour(0.039f, 0.047f, 0.051f, 0.55f);

	public static readonly HudColour White = new HudColour(0.957f, 0.965f, 0.957f, 1f);

	public static bool Visible(float doneAge)
	{
		return doneAge < 0.4f;
	}

	public static int Build(Span<HudShape> into, float left, float y, float width, float height, float fraction, HudColour colour, float doneAge, float now)
	{
		if (!(width > 0f) || !(height > 0f) || !Visible(doneAge) || into.Length < 20)
		{
			return 0;
		}
		int n = 0;
		bool flag = doneAge >= 0f;
		float num = (flag ? 1f : Math.Clamp(fraction, 0f, 1f));
		float num2 = 1f;
		if (flag && doneAge > 0.15f)
		{
			float num3 = Math.Clamp((doneAge - 0.15f) / 0.25f, 0f, 1f);
			height *= 1f - Ease.Smoothstep(num3);
			num2 = 1f - num3;
			if (height < 0.5f)
			{
				return 0;
			}
		}
		float num4 = Math.Min(height * 0.9f, width * 0.2f);
		float num5 = width - 2f * num4;
		float num6 = left + num4;
		float num7 = ((flag && doneAge <= 0.15f) ? (1f - doneAge / 0.15f) : 0f);
		HudColour hudColour = colour.Mix(White, num7 * 0.85f).Faded(num2);
		Rect(into, ref n, num6 + num5 / 2f, y, num5, height, Track.Faded(num2));
		if (num > 0f)
		{
			Rect(into, ref n, num6 + num5 * num / 2f, y, num5 * num, height, hudColour);
		}
		bool flag2 = num5 >= 60f;
		if (flag2 && !flag && num > 0.08f)
		{
			float num8 = Fract(now / 1.1f);
			float num9 = Math.Min(num5 * num, Math.Max(height * 1.5f, num5 * 0.12f));
			float x = num6 + (num5 * num - num9) * num8 + num9 / 2f;
			Rect(into, ref n, x, y, num9, height * 0.5f, White.Faded(0.22f * num2));
		}
		int num10 = 1;
		while (flag2 && num10 < 10)
		{
			float num11 = num6 + num5 * (float)num10 / 10f;
			Line(into, ref n, num11, y - height * 0.32f, num11, y + height * 0.32f, Math.Max(1f, height * 0.12f), Tick.Faded(num2));
			num10++;
		}
		if (num > 0f && num < 1f)
		{
			float num12 = num6 + num5 * num;
			Line(into, ref n, num12, y - height * 0.7f, num12, y + height * 0.7f, Math.Max(1.5f, height * 0.18f), White.Faded(0.9f * num2));
		}
		Cell(into, ref n, left + num4 / 2f, y, num4, height, (num > 0f) ? hudColour : Track.Faded(num2));
		Cell(into, ref n, left + width - num4 / 2f, y, num4, height, (num >= 1f) ? hudColour : Track.Faded(num2));
		return n;
	}

	private static float Fract(float v)
	{
		return v - MathF.Floor(v);
	}

	private static void Rect(Span<HudShape> into, ref int n, float x, float y, float w, float h, HudColour c)
	{
		into[n++] = new HudShape
		{
			Kind = HudShapeKind.Rect,
			X = x,
			Y = y,
			W = w,
			H = h,
			R = c.R,
			G = c.G,
			B = c.B,
			A = c.A
		};
	}

	private static void Cell(Span<HudShape> into, ref int n, float x, float y, float w, float h, HudColour c)
	{
		into[n++] = new HudShape
		{
			Kind = HudShapeKind.Cell,
			X = x,
			Y = y,
			W = w,
			H = h,
			R = c.R,
			G = c.G,
			B = c.B,
			A = c.A
		};
	}

	private static void Line(Span<HudShape> into, ref int n, float x0, float y0, float x1, float y1, float t, HudColour c)
	{
		into[n++] = new HudShape
		{
			Kind = HudShapeKind.Line,
			X = x0,
			Y = y0,
			W = x1,
			H = y1,
			T = t,
			R = c.R,
			G = c.G,
			B = c.B,
			A = c.A
		};
	}
}
