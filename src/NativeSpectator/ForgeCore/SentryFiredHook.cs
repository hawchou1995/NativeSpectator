using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(SentryGunInstance_Firing_Bullets), "FireBullet")]
internal static class SentryFiredHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(SentryGunInstance_Firing_Bullets __instance)
	{
		GameHooks.SentryFired.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(SentryGunInstance_Firing_Bullets __instance, bool __runOriginal)
	{
		GameHooks.SentryFired.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, SentryGunInstance_Firing_Bullets __instance)
	{
		if (__exception != null)
		{
			GameHooks.SentryFired.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
