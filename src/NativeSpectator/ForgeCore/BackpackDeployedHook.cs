using System;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(PlayerBackpack), "SetDeployed")]
internal static class BackpackDeployedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Before(PlayerBackpack __instance, InventorySlot slot, bool mode, out BackpackDeploy __state)
	{
		__state = new BackpackDeploy(__instance, slot, mode);
		GameHooks.BackpackDeployed.RunBefore(__state);
		return !__state.Skipped;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BackpackDeploy __state, bool __runOriginal)
	{
		GameHooks.BackpackDeployed.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BackpackDeploy __state)
	{
		if (__exception != null)
		{
			GameHooks.BackpackDeployed.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
