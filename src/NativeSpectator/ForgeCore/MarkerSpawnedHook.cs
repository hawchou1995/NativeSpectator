using System;
using GameData;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_MarkerSpawner), "TrySpawnRandomPrefab")]
internal static class MarkerSpawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_MarkerSpawner __instance, ExpeditionFunction func, float randomSel, float randomRot, float randomRotNoise, out MarkerSpawn __state)
	{
		__state = new MarkerSpawn(__instance, func, randomSel, randomRot, randomRotNoise);
		GameHooks.MarkerSpawned.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(MarkerSpawn __state, bool functionWasSpawned, GameObject spawnedGO, bool __result, bool __runOriginal)
	{
		__state.FunctionWasSpawned = functionWasSpawned;
		__state.SpawnedObject = spawnedGO;
		__state.Result = __result;
		GameHooks.MarkerSpawned.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, MarkerSpawn __state)
	{
		if (__exception != null)
		{
			GameHooks.MarkerSpawned.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
