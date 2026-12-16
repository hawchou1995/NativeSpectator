using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ES_ScoutScream), "ActivateState")]
internal static class ScoutScreamActivatedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ES_ScoutScream __instance)
	{
		GameHooks.ScoutScreamActivated.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ES_ScoutScream __instance, bool __runOriginal)
	{
		GameHooks.ScoutScreamActivated.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ES_ScoutScream __instance)
	{
		if (__exception != null)
		{
			GameHooks.ScoutScreamActivated.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
