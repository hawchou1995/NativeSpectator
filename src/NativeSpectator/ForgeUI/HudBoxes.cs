using System;

namespace ForgeUI;

internal static class HudBoxes
{
	public const float Tolerance = 6f;

	public static HudBox? Settle(HudBox? kept, HudBox? measured)
	{
		if (kept.HasValue)
		{
			HudBox valueOrDefault = kept.GetValueOrDefault();
			if (measured.HasValue)
			{
				HudBox valueOrDefault2 = measured.GetValueOrDefault();
				return (Math.Abs(valueOrDefault.Left - valueOrDefault2.Left) > 6f || Math.Abs(valueOrDefault.Right - valueOrDefault2.Right) > 6f || Math.Abs(valueOrDefault.Bottom - valueOrDefault2.Bottom) > 6f || Math.Abs(valueOrDefault.Top - valueOrDefault2.Top) > 6f) ? valueOrDefault2 : valueOrDefault;
			}
		}
		return measured;
	}

	public static float Step(float size, float step = 8f)
	{
		if (!(size <= 0f))
		{
			return MathF.Ceiling(size / step) * step;
		}
		return 0f;
	}
}
