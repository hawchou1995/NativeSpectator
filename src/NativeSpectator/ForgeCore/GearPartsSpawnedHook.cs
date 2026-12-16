using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(GearPartHolder), "OnAllPartsSpawned")]
internal static class GearPartsSpawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(GearPartHolder __instance)
	{
		GameHooks.GearPartsSpawned.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(GearPartHolder __instance, bool __runOriginal)
	{
		GameHooks.GearPartsSpawned.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, GearPartHolder __instance)
	{
		if (__exception != null)
		{
			GameHooks.GearPartsSpawned.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
