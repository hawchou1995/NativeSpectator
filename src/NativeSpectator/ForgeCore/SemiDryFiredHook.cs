using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(BWA_Semi), "OnFireShotEmptyClip")]
internal static class SemiDryFiredHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(BWA_Semi __instance)
	{
		GameHooks.SemiDryFired.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BWA_Semi __instance, bool __runOriginal)
	{
		GameHooks.SemiDryFired.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BWA_Semi __instance)
	{
		if (__exception != null)
		{
			GameHooks.SemiDryFired.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
