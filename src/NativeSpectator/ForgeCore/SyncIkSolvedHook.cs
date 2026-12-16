using System;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(PlayerSyncIK), "UpdateIK")]
internal static class SyncIkSolvedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(PlayerSyncIK __instance)
	{
		GameHooks.SyncIkSolved.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(PlayerSyncIK __instance, bool __runOriginal)
	{
		GameHooks.SyncIkSolved.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, PlayerSyncIK __instance)
	{
		if (__exception != null)
		{
			GameHooks.SyncIkSolved.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
