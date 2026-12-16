using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ItemSpawnManager), "SpawnItem")]
internal static class ItemSpawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(uint persistentID, ItemMode mode, out ItemSpawn __state)
	{
		__state = new ItemSpawn(persistentID, mode);
		GameHooks.ItemSpawned.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ItemSpawn __state, Item __result, bool __runOriginal)
	{
		__state.Item = __result;
		GameHooks.ItemSpawned.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ItemSpawn __state)
	{
		if (__exception != null)
		{
			GameHooks.ItemSpawned.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
