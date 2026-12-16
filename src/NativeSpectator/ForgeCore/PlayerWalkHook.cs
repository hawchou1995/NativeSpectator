using HarmonyLib;
using Player;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(PLOC_Base), "GetHorizontalVelocityFromInput")]
internal static class PlayerWalkHook
{
	[HarmonyPrefix]
	private static void Before(PLOC_Base __instance)
	{
		if (PlayerStats.Unslowed())
		{
			PlayerAgent owner = __instance.m_owner;
			if (owner != null && owner.IsLocallyOwned && owner.moveSpeedMult < 1f)
			{
				owner.moveSpeedMult = 1f;
			}
		}
	}

	[HarmonyPostfix]
	private static void After(PLOC_Base __instance, ref Vector3 __result)
	{
		if (PlayerStats.Walking)
		{
			PlayerAgent owner = __instance.m_owner;
			if (owner != null && owner.IsLocallyOwned)
			{
				__result = PlayerStats.Walked(owner, __result);
			}
		}
	}
}
