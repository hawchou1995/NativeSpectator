using System;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(PlayerManager), "OnPlayerSpawned")]
internal static class PlayerManagerSpawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(pPlayerSpawnData __0)
	{
		GameHooks.PlayerManagerSpawned.RunBefore(__0);
	}

	[HarmonyPostfix]
	[HarmonyPriority(800)]
	private static void After(pPlayerSpawnData __0, bool __runOriginal)
	{
		GameHooks.PlayerManagerSpawned.RunAfter(__0, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, pPlayerSpawnData __0)
	{
		if (__exception != null)
		{
			GameHooks.PlayerManagerSpawned.RunFaulted(__0, __exception);
		}
		return __exception;
	}
}
