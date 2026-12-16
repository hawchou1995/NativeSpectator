using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

internal static class GearReloadHooks
{
	[HarmonyPatch(typeof(BulletWeapon), "get_ReloadTime")]
	[HarmonyPostfix]
	private static void Postfix(BulletWeapon __instance, ref float __result)
	{
		if (__instance == null)
		{
			return;
		}
		try
		{
			__result *= Gear.ReloadFactor(__instance, __result);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-reload-lease-failed", "A reload lease failed: " + ex);
		}
	}
}
