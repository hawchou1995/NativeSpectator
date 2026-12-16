using System;

namespace ForgeUI;

internal static class CrosshairRules
{
	public static bool Drawn(bool visible, bool hideWhileAiming, bool aiming)
	{
		if (visible)
		{
			return !(hideWhileAiming && aiming);
		}
		return false;
	}

	public static int Graphics(bool visible, bool hideWhileAiming, bool aiming, bool ring, bool dot, int ticks, bool mark)
	{
		if (!Drawn(visible, hideWhileAiming, aiming))
		{
			return 0;
		}
		return (ring ? 1 : 0) + (dot ? 1 : 0) + Math.Max(0, ticks) + (mark ? 1 : 0);
	}
}
