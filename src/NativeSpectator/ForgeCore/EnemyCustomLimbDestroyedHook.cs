using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(Dam_EnemyDamageLimb_Custom), "DestroyLimb")]
internal static class EnemyCustomLimbDestroyedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Dam_EnemyDamageLimb_Custom __instance)
	{
		GameHooks.EnemyCustomLimbDestroyed.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(Dam_EnemyDamageLimb_Custom __instance, bool __runOriginal)
	{
		GameHooks.EnemyCustomLimbDestroyed.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, Dam_EnemyDamageLimb_Custom __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemyCustomLimbDestroyed.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
