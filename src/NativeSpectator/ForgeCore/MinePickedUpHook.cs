using System;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(MineDeployerInstance), "SyncedPickup")]
internal static class MinePickedUpHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(MineDeployerInstance __instance, PlayerAgent __0)
	{
		GameHooks.MinePickedUp.RunBefore((__instance, __0));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(MineDeployerInstance __instance, PlayerAgent __0, bool __runOriginal)
	{
		GameHooks.MinePickedUp.RunAfter((__instance, __0), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, MineDeployerInstance __instance, PlayerAgent __0)
	{
		if (__exception != null)
		{
			GameHooks.MinePickedUp.RunFaulted((__instance, __0), __exception);
		}
		return __exception;
	}
}
