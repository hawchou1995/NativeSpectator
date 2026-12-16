using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(Dam_EnemyDamageLimb), "DestroyLimb")]
internal static class EnemyLimbDestroyedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Dam_EnemyDamageLimb __instance)
	{
		GameHooks.EnemyLimbDestroyed.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(Dam_EnemyDamageLimb __instance, bool __runOriginal)
	{
		GameHooks.EnemyLimbDestroyed.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, Dam_EnemyDamageLimb __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemyLimbDestroyed.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
