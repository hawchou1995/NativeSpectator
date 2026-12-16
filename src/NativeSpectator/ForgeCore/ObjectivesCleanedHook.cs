using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(PUI_GameObjectives), "OnLevelCleanup")]
internal static class ObjectivesCleanedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(PUI_GameObjectives __instance)
	{
		GameHooks.ObjectivesCleaned.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(PUI_GameObjectives __instance, bool __runOriginal)
	{
		GameHooks.ObjectivesCleaned.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, PUI_GameObjectives __instance)
	{
		if (__exception != null)
		{
			GameHooks.ObjectivesCleaned.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
