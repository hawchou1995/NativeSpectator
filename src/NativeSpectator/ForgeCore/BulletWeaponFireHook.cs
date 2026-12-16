using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(BulletWeapon), "Fire")]
internal static class BulletWeaponFireHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(BulletWeapon __instance)
	{
		GameHooks.Fire.BulletWeapon.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BulletWeapon __instance, bool __runOriginal)
	{
		GameHooks.Fire.BulletWeapon.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BulletWeapon __instance)
	{
		if (__exception != null)
		{
			GameHooks.Fire.BulletWeapon.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
