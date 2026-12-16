using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(BWA_Auto), "OnFireShotEmptyClip")]
internal static class AutoDryFiredHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(BWA_Auto __instance)
	{
		GameHooks.AutoDryFired.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BWA_Auto __instance, bool __runOriginal)
	{
		GameHooks.AutoDryFired.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BWA_Auto __instance)
	{
		if (__exception != null)
		{
			GameHooks.AutoDryFired.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
