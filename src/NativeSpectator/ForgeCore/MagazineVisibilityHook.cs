using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(BulletWeapon), "SetMagazineVisibile")]
internal static class MagazineVisibilityHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(BulletWeapon __instance, bool value)
	{
		GameHooks.MagazineVisibility.RunBefore((__instance, value));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BulletWeapon __instance, bool value, bool __runOriginal)
	{
		GameHooks.MagazineVisibility.RunAfter((__instance, value), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BulletWeapon __instance, bool value)
	{
		if (__exception != null)
		{
			GameHooks.MagazineVisibility.RunFaulted((__instance, value), __exception);
		}
		return __exception;
	}
}
