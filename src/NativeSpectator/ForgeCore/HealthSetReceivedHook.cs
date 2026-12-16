using System;
using HarmonyLib;

namespace ForgeCore;

internal static class HealthSetReceivedHook
{
	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveSetHealth")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void PlayerBefore(Dam_PlayerDamageBase __instance)
	{
		GameHooks.HealthSetReceived.RunBefore(__instance);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveSetHealth")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void PlayerAfter(Dam_PlayerDamageBase __instance, bool __runOriginal)
	{
		GameHooks.HealthSetReceived.RunAfter(__instance, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ReceiveSetHealth")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? PlayerFaulted(Exception? __exception, Dam_PlayerDamageBase __instance)
	{
		return Faulted(__exception, __instance);
	}

	[HarmonyPatch(typeof(Dam_EnemyDamageBase), "ReceiveSetHealth")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void EnemyBefore(Dam_EnemyDamageBase __instance)
	{
		GameHooks.HealthSetReceived.RunBefore(__instance);
	}

	[HarmonyPatch(typeof(Dam_EnemyDamageBase), "ReceiveSetHealth")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void EnemyAfter(Dam_EnemyDamageBase __instance, bool __runOriginal)
	{
		GameHooks.HealthSetReceived.RunAfter(__instance, __runOriginal);
	}

	[HarmonyPatch(typeof(Dam_EnemyDamageBase), "ReceiveSetHealth")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? EnemyFaulted(Exception? __exception, Dam_EnemyDamageBase __instance)
	{
		return Faulted(__exception, __instance);
	}

	private static Exception? Faulted(Exception? error, Dam_SyncedDamageBase receiver)
	{
		if (error != null)
		{
			GameHooks.HealthSetReceived.RunFaulted(receiver, error);
		}
		return error;
	}
}
