using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ShotgunSynced), "Fire")]
internal static class ShotgunSyncedFireHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ShotgunSynced __instance)
	{
		GameHooks.Fire.ShotgunSynced.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ShotgunSynced __instance, bool __runOriginal)
	{
		GameHooks.Fire.ShotgunSynced.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ShotgunSynced __instance)
	{
		if (__exception != null)
		{
			GameHooks.Fire.ShotgunSynced.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
