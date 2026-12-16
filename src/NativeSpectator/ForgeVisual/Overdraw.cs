using System;

namespace ForgeVisual;

internal static class Overdraw
{
	internal const float ScreenBudget = 5f;

	internal const float MaxShed = 0.85f;

	private const float MinDistance = 0.3f;

	private const float Aspect = 1.7777778f;

	private const float FadeBand = 0.15f;

	internal static float Coverage(float size, float distance, float tanHalfFov)
	{
		float num = 2f * Math.Max(distance, 0.3f) * Math.Max(tanHalfFov, 0.01f);
		float num2 = size * size / (num * num * 1.7777778f);
		if (!(num2 > 1f))
		{
			return num2;
		}
		return 1f;
	}

	internal static float Shed(float total, float sheddable, float budget)
	{
		if (total <= budget || sheddable <= 0f)
		{
			return 0f;
		}
		return Math.Min(0.85f, (total - budget) / sheddable);
	}

	internal static float Fade(float cut, float shed)
	{
		if (shed <= 0f)
		{
			return 1f;
		}
		float num = (cut - shed) / 0.15f;
		if (!(num <= 0f))
		{
			if (!(num >= 1f))
			{
				return num;
			}
			return 1f;
		}
		return 0f;
	}
}
