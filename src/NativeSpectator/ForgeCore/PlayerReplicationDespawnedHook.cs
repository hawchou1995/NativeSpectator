using System;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(PlayerReplicationManager), "OnDeSpawn")]
internal static class PlayerReplicationDespawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(PlayerReplicationManager __instance)
	{
		GameHooks.PlayerReplicationDespawned.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(800)]
	private static void After(PlayerReplicationManager __instance, bool __runOriginal)
	{
		GameHooks.PlayerReplicationDespawned.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, PlayerReplicationManager __instance)
	{
		if (__exception != null)
		{
			GameHooks.PlayerReplicationDespawned.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
