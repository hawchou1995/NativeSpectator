using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ItemEquippable), "SetAttachedFlashlightEnabled")]
internal static class FlashlightSetHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ItemEquippable __instance, bool __0)
	{
		GameHooks.FlashlightSet.RunBefore((__instance, __0));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ItemEquippable __instance, bool __0, bool __runOriginal)
	{
		GameHooks.FlashlightSet.RunAfter((__instance, __0), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ItemEquippable __instance, bool __0)
	{
		if (__exception != null)
		{
			GameHooks.FlashlightSet.RunFaulted((__instance, __0), __exception);
		}
		return __exception;
	}
}
