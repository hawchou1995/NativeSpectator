using System;

namespace ForgeVisual;

internal static class CullMath
{
	internal const float ReturnShare = 0.9f;

	internal const float ViewPadding = 1.2f;

	internal static float TanCone(float tanHalfFov, float aspect)
	{
		float num = tanHalfFov * Math.Max(aspect, 0.1f);
		return (float)Math.Sqrt(tanHalfFov * tanHalfFov + num * num) * 1.2f;
	}

	internal static bool Hidden(bool wasHidden, float dx, float dy, float dz, float radius, float limit, float fx, float fy, float fz, float tanCone)
	{
		float num = dx * dx + dy * dy + dz * dz;
		if (num <= radius * radius)
		{
			return false;
		}
		if (limit > 0f)
		{
			float num2 = (wasHidden ? (limit * 0.9f) : limit) + radius;
			if (num > num2 * num2)
			{
				return true;
			}
		}
		float num3 = dx * fx + dy * fy + dz * fz;
		if (num3 < 0f - radius)
		{
			return true;
		}
		float num4 = num - num3 * num3;
		float num5 = ((num4 > 0f) ? ((float)Math.Sqrt(num4)) : 0f);
		float num6 = radius * (float)Math.Sqrt(1f + tanCone * tanCone);
		return num5 - num6 > Math.Max(num3, 0f) * tanCone;
	}
}
