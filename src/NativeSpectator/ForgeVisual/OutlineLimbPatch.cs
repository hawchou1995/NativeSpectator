using System;

namespace ForgeVisual;

internal static class OutlineLimbPatch
{
	internal static void Destroyed(Dam_EnemyDamageLimb __instance)
	{
		try
		{
			Dam_EnemyDamageBase @base = __instance.m_base;
			OutlineDraw.LimbDestroyed((@base == null) ? null : @base.Owner);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-outline-limb-update-failed", "Outline limb update failed: " + ex);
		}
	}
}
