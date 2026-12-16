using System;
using Enemies;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(ES_EnemyAttackBase), "DoStartAttack")]
internal static class EnemyAttackStartedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ES_EnemyAttackBase __instance, Vector3 attackTargetPosition, int animIndex)
	{
		GameHooks.EnemyAttackStarted.RunBefore((__instance, attackTargetPosition, animIndex));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ES_EnemyAttackBase __instance, Vector3 attackTargetPosition, int animIndex, bool __runOriginal)
	{
		GameHooks.EnemyAttackStarted.RunAfter((__instance, attackTargetPosition, animIndex), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ES_EnemyAttackBase __instance, Vector3 attackTargetPosition, int animIndex)
	{
		if (__exception != null)
		{
			GameHooks.EnemyAttackStarted.RunFaulted((__instance, attackTargetPosition, animIndex), __exception);
		}
		return __exception;
	}
}
