using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(MineDeployerInstance), "OnSpawn")]
internal static class MineSpawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(MineDeployerInstance __instance)
	{
		GameHooks.MineSpawned.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(MineDeployerInstance __instance, bool __runOriginal)
	{
		GameHooks.MineSpawned.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, MineDeployerInstance __instance)
	{
		if (__exception != null)
		{
			GameHooks.MineSpawned.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
