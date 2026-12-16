using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

internal static class EnemyScreamedHook
{
	[HarmonyPatch(typeof(ES_Scream), "OnStateShouldBeActivated")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void ClientBefore(ES_Scream __instance)
	{
		GameHooks.EnemyScreamed.RunBefore(__instance);
	}

	[HarmonyPatch(typeof(ES_Scream), "OnStateShouldBeActivated")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void ClientAfter(ES_Scream __instance, bool __runOriginal)
	{
		GameHooks.EnemyScreamed.RunAfter(__instance, __runOriginal);
	}

	[HarmonyPatch(typeof(ES_Scream), "OnStateShouldBeActivated")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? ClientFaulted(Exception? __exception, ES_Scream __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemyScreamed.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
