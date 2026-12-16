using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(GlueGun), "FireBurst")]
internal static class GlueBurstFiredHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(GlueGun __instance)
	{
		GameHooks.GlueBurstFired.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(GlueGun __instance, bool __runOriginal)
	{
		GameHooks.GlueBurstFired.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, GlueGun __instance)
	{
		if (__exception != null)
		{
			GameHooks.GlueBurstFired.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
