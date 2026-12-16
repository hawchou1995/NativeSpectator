using System;

namespace ForgeReplay;

internal readonly record struct GunDamage(float Damage, float FalloffStart, float FalloffEnd, float Precision, int Booster = 0, bool Piercing = false, float SentryLong = 0f, float SentryShort = 0f)
{
	private const float FalloffFloor = 0.1f;

	internal float At(float metres)
	{
		if (metres <= FalloffStart)
		{
			return Damage;
		}
		if (FalloffEnd <= FalloffStart)
		{
			return Damage * 0.1f;
		}
		return Damage * Math.Max(0.1f, 1f - (metres - FalloffStart) / (FalloffEnd - FalloffStart));
	}
}
