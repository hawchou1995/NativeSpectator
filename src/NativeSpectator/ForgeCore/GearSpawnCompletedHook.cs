using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ItemEquippable), "OnGearSpawnComplete")]
internal static class GearSpawnCompletedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ItemEquippable __instance)
	{
		GameHooks.GearSpawnCompleted.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ItemEquippable __instance, bool __runOriginal)
	{
		GameHooks.GearSpawnCompleted.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ItemEquippable __instance)
	{
		if (__exception != null)
		{
			GameHooks.GearSpawnCompleted.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
