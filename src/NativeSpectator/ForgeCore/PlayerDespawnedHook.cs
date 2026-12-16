using System;
using HarmonyLib;
using Player;
using SNetwork;

namespace ForgeCore;

[HarmonyPatch(typeof(PlayerManager), "OnPlayerDespawned")]
internal static class PlayerDespawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(SNet_Player snetPlayer)
	{
		GameHooks.PlayerDespawned.RunBefore(snetPlayer);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(SNet_Player snetPlayer, bool __runOriginal)
	{
		GameHooks.PlayerDespawned.RunAfter(snetPlayer, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, SNet_Player snetPlayer)
	{
		if (__exception != null)
		{
			GameHooks.PlayerDespawned.RunFaulted(snetPlayer, __exception);
		}
		return __exception;
	}
}
