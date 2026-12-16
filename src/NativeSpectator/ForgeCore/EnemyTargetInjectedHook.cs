using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(EnemyAI), "InjectPropagatedTarget")]
internal static class EnemyTargetInjectedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(EnemyAI __instance)
	{
		GameHooks.EnemyTargetInjected.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(EnemyAI __instance, bool __runOriginal)
	{
		GameHooks.EnemyTargetInjected.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, EnemyAI __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemyTargetInjected.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
