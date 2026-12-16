using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

internal static class EnemyScreamStartedHook
{
	[HarmonyPatch(typeof(ES_Scream), "ActivateState", new Type[] { })]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void HostBefore(ES_Scream __instance)
	{
		GameHooks.EnemyScreamStarted.RunBefore(__instance);
	}

	[HarmonyPatch(typeof(ES_Scream), "ActivateState", new Type[] { })]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void HostAfter(ES_Scream __instance, bool __runOriginal)
	{
		GameHooks.EnemyScreamStarted.RunAfter(__instance, __runOriginal);
	}

	[HarmonyPatch(typeof(ES_Scream), "ActivateState", new Type[] { })]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? HostFaulted(Exception? __exception, ES_Scream __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemyScreamStarted.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
