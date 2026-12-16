using System;

namespace ForgeReplay;

internal readonly record struct SwingDamage(float Light, float Charged, float LightPrecision, float ChargedPrecision, float LightBack, float ChargedBack, float LightSleeper, float ChargedSleeper, float FullCharge, float Reach, bool Multiple, float LightFrom, float LightTo, float ChargedFrom, float ChargedTo)
{
	internal float Share(float heldSeconds)
	{
		float num = ((FullCharge > 0f) ? Math.Clamp(heldSeconds / FullCharge, 0f, 1f) : 1f);
		return num * num * num;
	}
}
