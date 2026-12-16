using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(EnemyAI), "ModeChange")]
internal static class EnemyModeChangedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(EnemyAI __instance)
	{
		GameHooks.EnemyModeChanged.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(EnemyAI __instance, bool __runOriginal)
	{
		GameHooks.EnemyModeChanged.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, EnemyAI __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemyModeChanged.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
