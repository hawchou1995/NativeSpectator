using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(Dam_EnemyDamageBase), "ReceiveMeleeDamage")]
internal static class EnemyMeleeReceivedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Dam_EnemyDamageBase __instance, pFullDamageData __0, out (Dam_EnemyDamageBase, pFullDamageData) __state)
	{
		__state = (__instance, __0);
		GameHooks.EnemyMeleeReceived.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After((Dam_EnemyDamageBase Receiver, pFullDamageData Data) __state, bool __runOriginal)
	{
		GameHooks.EnemyMeleeReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, (Dam_EnemyDamageBase Receiver, pFullDamageData Data) __state)
	{
		if (__exception != null)
		{
			GameHooks.EnemyMeleeReceived.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
