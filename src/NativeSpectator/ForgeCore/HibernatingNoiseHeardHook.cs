using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(EB_Hibernating), "OnNoiseDetected")]
internal static class HibernatingNoiseHeardHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(EB_Hibernating __instance, ref NM_NoiseData noiseData, float distance01)
	{
		GameHooks.HibernatingNoiseHeard.RunBefore((__instance, noiseData, distance01));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(EB_Hibernating __instance, ref NM_NoiseData noiseData, float distance01, bool __runOriginal)
	{
		GameHooks.HibernatingNoiseHeard.RunAfter((__instance, noiseData, distance01), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, EB_Hibernating __instance, ref NM_NoiseData noiseData, float distance01)
	{
		if (__exception != null)
		{
			GameHooks.HibernatingNoiseHeard.RunFaulted((__instance, noiseData, distance01), __exception);
		}
		return __exception;
	}
}
