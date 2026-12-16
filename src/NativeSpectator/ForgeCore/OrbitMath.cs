using System;

namespace ForgeCore;

internal static class OrbitMath
{
	public static float Pulled(float hitDistance, float length, float radius)
	{
		return Math.Clamp(hitDistance, Math.Min(radius, length), length);
	}

	public static float Blend(float at, bool outward, float dt, float seconds)
	{
		float num = ((seconds > 0f) ? (dt / seconds) : 1f);
		return Math.Clamp(at + (outward ? num : (0f - num)), 0f, 1f);
	}
}
