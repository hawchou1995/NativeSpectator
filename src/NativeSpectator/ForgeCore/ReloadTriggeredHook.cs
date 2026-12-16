using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ItemEquippable), "TryTriggerReloadAnimationSequence")]
internal static class ReloadTriggeredHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ItemEquippable __instance)
	{
		GameHooks.ReloadTriggered.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ItemEquippable __instance, bool __runOriginal)
	{
		GameHooks.ReloadTriggered.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ItemEquippable __instance)
	{
		if (__exception != null)
		{
			GameHooks.ReloadTriggered.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
