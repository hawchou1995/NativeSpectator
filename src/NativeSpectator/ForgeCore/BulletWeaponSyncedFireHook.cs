using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(BulletWeaponSynced), "Fire")]
internal static class BulletWeaponSyncedFireHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(BulletWeaponSynced __instance)
	{
		GameHooks.Fire.BulletWeaponSynced.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BulletWeaponSynced __instance, bool __runOriginal)
	{
		GameHooks.Fire.BulletWeaponSynced.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BulletWeaponSynced __instance)
	{
		if (__exception != null)
		{
			GameHooks.Fire.BulletWeaponSynced.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
