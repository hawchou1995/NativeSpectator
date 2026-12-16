using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(EnemySync), "OnDespawn")]
internal static class EnemySyncDespawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(EnemySync __instance)
	{
		GameHooks.EnemySyncDespawned.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(EnemySync __instance, bool __runOriginal)
	{
		GameHooks.EnemySyncDespawned.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, EnemySync __instance)
	{
		if (__exception != null)
		{
			GameHooks.EnemySyncDespawned.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
