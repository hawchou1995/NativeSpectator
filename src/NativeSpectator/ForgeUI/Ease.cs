using System;

namespace ForgeUI;

public static class Ease
{
	public static float Clamp01(float t)
	{
		if (!float.IsNaN(t))
		{
			if (!(t < 0f))
			{
				if (!(t > 1f))
				{
					return t;
				}
				return 1f;
			}
			return 0f;
		}
		return 0f;
	}

	public static float Lerp(float from, float to, float t)
	{
		return from + (to - from) * Clamp01(t);
	}

	public static float Smoothstep(float t)
	{
		t = Clamp01(t);
		return t * t * (3f - 2f * t);
	}

	public static float OutCubic(float t)
	{
		t = Clamp01(t);
		float num = 1f - t;
		return 1f - num * num * num;
	}

	public static float InCubic(float t)
	{
		t = Clamp01(t);
		return t * t * t;
	}

	public static float InOutCubic(float t)
	{
		t = Clamp01(t);
		if (!(t < 0.5f))
		{
			return 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f;
		}
		return 4f * t * t * t;
	}

	public static float OutBack(float t)
	{
		t = Clamp01(t) - 1f;
		return 1f + t * t * (2.70158f * t + 1.70158f);
	}

	public static float Blink(float seconds, float hertz)
	{
		if (!(seconds * hertz % 1f < 0.5f))
		{
			return 0f;
		}
		return 1f;
	}

	public static float Pulse(float seconds, float hertz)
	{
		return 0.5f - 0.5f * MathF.Cos(seconds * hertz * ((float)Math.PI * 2f));
	}

	public static float Damp(float current, float target, float rate, float dt)
	{
		return current + (target - current) * (1f - MathF.Exp((0f - Math.Max(0f, rate)) * Math.Max(0f, dt)));
	}
}
