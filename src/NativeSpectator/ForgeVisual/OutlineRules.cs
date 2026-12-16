using System;

namespace ForgeVisual;

internal static class OutlineRules
{
	public const float DefaultWidth = 1.6f;

	public const float NearAlways = 3f;

	public const float ViewCosine = -0.1f;

	public const int RefreshPerFrame = 24;

	public const int LimbSettleFrames = 45;

	public const float WakeSeconds = 6f;

	public const float WakeScanSeconds = 0.25f;

	public const float Unlimited = 1000000f;

	public static float PixelWidth(float width1080, int screenHeight)
	{
		return width1080 * (float)Math.Max(1, screenHeight) / 1080f;
	}

	public static bool WakeScanDue(float now, float wakeUntil, float nextScan)
	{
		if (now < wakeUntil)
		{
			return now >= nextScan;
		}
		return false;
	}

	public static float Until(float now, float seconds)
	{
		if (!(seconds > 0f))
		{
			return float.PositiveInfinity;
		}
		return now + seconds;
	}

	public static string? Problem(OutlineColor color, float seconds)
	{
		if (!color.Valid)
		{
			return "the colour must be finite, not negative, with alpha 0..1";
		}
		if (!float.IsFinite(seconds) || seconds < 0f)
		{
			return "seconds must be 0 (until removed) or more";
		}
		return null;
	}
}
