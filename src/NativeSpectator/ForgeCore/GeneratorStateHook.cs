using System;
using HarmonyLib;
using LevelGeneration;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_PowerGenerator_Core), "OnStateChange")]
internal static class GeneratorStateHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_PowerGenerator_Core __instance, pPowerGeneratorState newState)
	{
		GameHooks.GeneratorState.RunBefore((__instance, newState));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(LG_PowerGenerator_Core __instance, pPowerGeneratorState newState, bool __runOriginal)
	{
		GameHooks.GeneratorState.RunAfter((__instance, newState), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, LG_PowerGenerator_Core __instance, pPowerGeneratorState newState)
	{
		if (__exception != null)
		{
			GameHooks.GeneratorState.RunFaulted((__instance, newState), __exception);
		}
		return __exception;
	}
}
