using System;
using System.Collections.Generic;
using System.Reflection;
using Agents;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch]
internal static class EnemyHitSentHook
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.DeclaredMethod(typeof(Dam_EnemyDamageBase), "BulletDamage");
		yield return AccessTools.DeclaredMethod(typeof(Dam_EnemyDamageBase), "MeleeDamage");
	}

	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Dam_EnemyDamageBase __instance, float __0, Agent __1, Vector3 __2, out (Dam_EnemyDamageBase, Agent?, Vector3, float) __state)
	{
		__state = (__instance, __1, __2, __0);
		GameHooks.EnemyHitSent.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After((Dam_EnemyDamageBase Receiver, Agent? Source, Vector3 Position, float Damage) __state, bool __runOriginal)
	{
		GameHooks.EnemyHitSent.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, (Dam_EnemyDamageBase Receiver, Agent? Source, Vector3 Position, float Damage) __state)
	{
		if (__exception != null)
		{
			GameHooks.EnemyHitSent.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
