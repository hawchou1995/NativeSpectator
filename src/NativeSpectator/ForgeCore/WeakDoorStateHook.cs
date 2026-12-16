using System;
using HarmonyLib;
using LevelGeneration;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_WeakDoor), "OnSyncDoorStateChange")]
internal static class WeakDoorStateHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_WeakDoor __instance, pDoorState state)
	{
		GameHooks.WeakDoorState.RunBefore((__instance, state));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(LG_WeakDoor __instance, pDoorState state, bool __runOriginal)
	{
		GameHooks.WeakDoorState.RunAfter((__instance, state), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, LG_WeakDoor __instance, pDoorState state)
	{
		if (__exception != null)
		{
			GameHooks.WeakDoorState.RunFaulted((__instance, state), __exception);
		}
		return __exception;
	}
}
