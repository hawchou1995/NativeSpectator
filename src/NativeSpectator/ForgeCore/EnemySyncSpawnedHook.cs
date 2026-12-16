using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(EnemySync), "OnSpawn")]
internal static class EnemySyncSpawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(EnemySync __instance, pEnemySpawnData spawnData)
	{
		GameHooks.EnemySyncSpawned.RunBefore((__instance, spawnData));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(EnemySync __instance, pEnemySpawnData spawnData, bool __runOriginal)
	{
		GameHooks.EnemySyncSpawned.RunAfter((__instance, spawnData), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, EnemySync __instance, pEnemySpawnData spawnData)
	{
		if (__exception != null)
		{
			GameHooks.EnemySyncSpawned.RunFaulted((__instance, spawnData), __exception);
		}
		return __exception;
	}
}
