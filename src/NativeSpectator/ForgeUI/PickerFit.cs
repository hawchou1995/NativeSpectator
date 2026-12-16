using System;

namespace ForgeUI;

internal static class PickerFit
{
	internal const float MinScale = 0.6f;

	internal static (float Scale, float Origin) Fit(float low, float high, float visibleLow, float visibleHigh)
	{
		float num = Math.Max(0.001f, high - low);
		float num2 = Math.Clamp(Math.Max(0f, visibleHigh - visibleLow) / num, 0.6f, 1f);
		float item = (visibleLow + visibleHigh) / 2f - num2 * (low + high) / 2f;
		return (Scale: num2, Origin: item);
	}
}
