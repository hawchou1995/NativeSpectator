using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(BulletWeapon), "OnWield")]
internal static class BulletWeaponWieldedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(BulletWeapon __instance)
	{
		GameHooks.BulletWeaponWielded.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BulletWeapon __instance, bool __runOriginal)
	{
		GameHooks.BulletWeaponWielded.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BulletWeapon __instance)
	{
		if (__exception != null)
		{
			GameHooks.BulletWeaponWielded.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
