using System;
using Agents;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(Dam_EnemyDamageBase), "ProcessReceivedDamage")]
internal static class EnemyDamageReceivedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Dam_EnemyDamageBase __instance, ref float damage, Agent damageSource, Vector3 position, Vector3 direction, ES_HitreactType hitreact, bool tryForceHitreact, int limbID, float staggerDamageMulti, DamageNoiseLevel damageNoiseLevel, uint gearCategoryId, out EnemyDamageCall __state)
	{
		__state = new EnemyDamageCall(__instance, damage, damageSource, position, direction, hitreact, tryForceHitreact, limbID, staggerDamageMulti, damageNoiseLevel, gearCategoryId);
		GameHooks.EnemyDamageReceived.RunBefore(__state);
		damage = __state.Damage;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(EnemyDamageCall __state, bool __result, bool __runOriginal)
	{
		__state.Applied = __result;
		GameHooks.EnemyDamageReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, EnemyDamageCall __state)
	{
		if (__exception != null)
		{
			GameHooks.EnemyDamageReceived.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
