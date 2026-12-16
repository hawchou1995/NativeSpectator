using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(SurvivalWave), "StopEvent")]
internal static class WaveStoppedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(SurvivalWave __instance)
	{
		GameHooks.WaveStopped.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(SurvivalWave __instance, bool __runOriginal)
	{
		GameHooks.WaveStopped.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, SurvivalWave __instance)
	{
		if (__exception != null)
		{
			GameHooks.WaveStopped.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
