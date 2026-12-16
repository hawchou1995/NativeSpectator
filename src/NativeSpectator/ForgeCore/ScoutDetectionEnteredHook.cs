using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ES_ScoutDetection), "CommonEnter")]
internal static class ScoutDetectionEnteredHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ES_ScoutDetection __instance)
	{
		GameHooks.ScoutDetectionEntered.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ES_ScoutDetection __instance, bool __runOriginal)
	{
		GameHooks.ScoutDetectionEntered.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ES_ScoutDetection __instance)
	{
		if (__exception != null)
		{
			GameHooks.ScoutDetectionEntered.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
