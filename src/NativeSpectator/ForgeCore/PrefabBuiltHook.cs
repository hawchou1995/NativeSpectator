using System;
using HarmonyLib;
using LevelGeneration;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_PrefabSpawner), "OnBuild")]
internal static class PrefabBuiltHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_PrefabSpawner __instance, out PrefabBuild __state)
	{
		__state = new PrefabBuild(__instance);
		GameHooks.PrefabBuilt.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(PrefabBuild __state, GameObject __result, bool __runOriginal)
	{
		__state.Built = __result;
		GameHooks.PrefabBuilt.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, PrefabBuild __state)
	{
		if (__exception != null)
		{
			GameHooks.PrefabBuilt.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
