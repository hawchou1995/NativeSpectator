using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(RundownManager), "OnExpeditionEnded")]
internal static class ExpeditionEndedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ExpeditionEndState endState)
	{
		GameHooks.ExpeditionEnded.RunBefore(endState);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ExpeditionEndState endState, bool __runOriginal)
	{
		GameHooks.ExpeditionEnded.RunAfter(endState, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ExpeditionEndState endState)
	{
		if (__exception != null)
		{
			GameHooks.ExpeditionEnded.RunFaulted(endState, __exception);
		}
		return __exception;
	}
}
