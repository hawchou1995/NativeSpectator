using System;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(PlayerReplicationManager), "OnSpawn")]
internal static class PlayerReplicationSpawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(pPlayerSpawnData __0)
	{
		GameHooks.PlayerReplicationSpawned.RunBefore(__0);
	}

	[HarmonyPostfix]
	[HarmonyPriority(800)]
	private static void After(pPlayerSpawnData __0, bool __runOriginal)
	{
		GameHooks.PlayerReplicationSpawned.RunAfter(__0, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, pPlayerSpawnData __0)
	{
		if (__exception != null)
		{
			GameHooks.PlayerReplicationSpawned.RunFaulted(__0, __exception);
		}
		return __exception;
	}
}
