using System;
using HarmonyLib;
using LevelGeneration;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_PickupItem_Sync), "OnStateChange")]
internal static class PickupItemStateHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_PickupItem_Sync __instance, pPickupItemState oldState, pPickupItemState newState, bool isRecall)
	{
		GameHooks.PickupItemState.RunBefore((__instance, oldState, newState, isRecall));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(LG_PickupItem_Sync __instance, pPickupItemState oldState, pPickupItemState newState, bool isRecall, bool __runOriginal)
	{
		GameHooks.PickupItemState.RunAfter((__instance, oldState, newState, isRecall), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, LG_PickupItem_Sync __instance, pPickupItemState oldState, pPickupItemState newState, bool isRecall)
	{
		if (__exception != null)
		{
			GameHooks.PickupItemState.RunFaulted((__instance, oldState, newState, isRecall), __exception);
		}
		return __exception;
	}
}
