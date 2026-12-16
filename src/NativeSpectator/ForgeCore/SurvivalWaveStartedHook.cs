using System;
using AIGraph;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(Mastermind), "TriggerSurvivalWave", new Type[]
{
	typeof(AIG_CourseNode),
	typeof(uint),
	typeof(uint),
	typeof(ushort),
	typeof(SurvivalWaveSpawnType),
	typeof(float),
	typeof(float),
	typeof(Vector3),
	typeof(bool),
	typeof(bool),
	typeof(Vector3),
	typeof(string)
}, new ArgumentType[]
{
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Out,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal
})]
internal static class SurvivalWaveStartedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Before(ref AIG_CourseNode refNode, uint settingsID, uint populationDataID, ref ushort eventID, ref SurvivalWaveSpawnType spawnType, float spawnDelay, float areaDistance, ref Vector3 position, bool playScreamOnSpawn, bool customSpawnDirection, Vector3 spawnDirection, ref string overrideWorldEventFilter, ref bool __result, out SurvivalWaveStart __state)
	{
		__state = new SurvivalWaveStart(refNode, settingsID, populationDataID, spawnType, spawnDelay, areaDistance, position, playScreamOnSpawn, customSpawnDirection, spawnDirection, overrideWorldEventFilter);
		GameHooks.SurvivalWaveStarted.RunBefore(__state);
		refNode = __state.RefNode;
		spawnType = __state.SpawnType;
		position = __state.Position;
		overrideWorldEventFilter = __state.WorldEventFilter;
		if (!__state.Refused)
		{
			return true;
		}
		__result = false;
		eventID = 0;
		return false;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(SurvivalWaveStart __state, bool __result, bool __runOriginal)
	{
		__state.Result = __result;
		GameHooks.SurvivalWaveStarted.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, SurvivalWaveStart __state)
	{
		if (__exception != null)
		{
			GameHooks.SurvivalWaveStarted.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
