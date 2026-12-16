using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ItemEquippable), "_TryTriggerReloadAnimationSequence_b__145_0")]
internal static class ReloadDoneHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ItemEquippable __instance)
	{
		GameHooks.ReloadDone.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ItemEquippable __instance, bool __runOriginal)
	{
		GameHooks.ReloadDone.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ItemEquippable __instance)
	{
		if (__exception != null)
		{
			GameHooks.ReloadDone.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
