using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ES_Hitreact), "DoHitReact")]
internal static class EnemyHitreactedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ES_Hitreact __instance)
	{
		GameHooks.EnemyHitreacted.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ES_Hitreact __instance, bool __runOriginal)
	{
		GameHooks.EnemyHitreacted.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ES_Hitreact __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemyHitreacted.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
