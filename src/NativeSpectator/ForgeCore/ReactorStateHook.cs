using System;
using HarmonyLib;
using LevelGeneration;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_WardenObjective_Reactor), "OnStateChange")]
internal static class ReactorStateHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_WardenObjective_Reactor __instance, pReactorState oldState, pReactorState newState, bool isDropinState)
	{
		GameHooks.ReactorState.RunBefore((__instance, oldState, newState, isDropinState));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(LG_WardenObjective_Reactor __instance, pReactorState oldState, pReactorState newState, bool isDropinState, bool __runOriginal)
	{
		GameHooks.ReactorState.RunAfter((__instance, oldState, newState, isDropinState), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, LG_WardenObjective_Reactor __instance, pReactorState oldState, pReactorState newState, bool isDropinState)
	{
		if (__exception != null)
		{
			GameHooks.ReactorState.RunFaulted((__instance, oldState, newState, isDropinState), __exception);
		}
		return __exception;
	}
}
