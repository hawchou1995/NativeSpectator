using System;
using ChainedPuzzles;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ChainedPuzzleInstance), "OnStateChange")]
internal static class PuzzleStateHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ChainedPuzzleInstance __instance, pChainedPuzzleState oldState, pChainedPuzzleState newState)
	{
		GameHooks.PuzzleState.RunBefore((__instance, oldState, newState));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ChainedPuzzleInstance __instance, pChainedPuzzleState oldState, pChainedPuzzleState newState, bool __runOriginal)
	{
		GameHooks.PuzzleState.RunAfter((__instance, oldState, newState), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ChainedPuzzleInstance __instance, pChainedPuzzleState oldState, pChainedPuzzleState newState)
	{
		if (__exception != null)
		{
			GameHooks.PuzzleState.RunFaulted((__instance, oldState, newState), __exception);
		}
		return __exception;
	}
}
