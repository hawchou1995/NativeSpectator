using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(BulletWeaponSynced), "OnGearSpawnComplete")]
internal static class SyncedGearSpawnCompletedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(BulletWeaponSynced __instance)
	{
		GameHooks.SyncedGearSpawnCompleted.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BulletWeaponSynced __instance, bool __runOriginal)
	{
		GameHooks.SyncedGearSpawnCompleted.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BulletWeaponSynced __instance)
	{
		if (__exception != null)
		{
			GameHooks.SyncedGearSpawnCompleted.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
