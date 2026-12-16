using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(EnemyAgent), "Setup")]
internal static class EnemySetupHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(EnemyAgent __instance)
	{
		GameHooks.EnemySetup.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(EnemyAgent __instance, bool __runOriginal)
	{
		GameHooks.EnemySetup.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, EnemyAgent __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemySetup.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
