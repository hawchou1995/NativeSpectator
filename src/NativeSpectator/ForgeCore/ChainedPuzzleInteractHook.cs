using System;
using ChainedPuzzles;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ChainedPuzzleInstance), "AttemptInteract", new Type[] { typeof(eChainedPuzzleInteraction) })]
internal static class ChainedPuzzleInteractHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Before(ChainedPuzzleInstance __instance)
	{
		bool num = GameHooks.ChainedPuzzleInteract.Skipped(__instance);
		GameHooks.ChainedPuzzleInteract.RunBefore(__instance);
		return !num;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ChainedPuzzleInstance __instance, bool __runOriginal)
	{
		GameHooks.ChainedPuzzleInteract.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(ChainedPuzzleInstance __instance, Exception? __exception)
	{
		if (__exception != null)
		{
			GameHooks.ChainedPuzzleInteract.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
