using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(PUI_GameObjectives), "RemoveProgressionObjective")]
internal static class ProgressionObjectiveRemovedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(PUI_GameObjectives __instance, int ID)
	{
		GameHooks.ProgressionObjectiveRemoved.RunBefore((__instance, ID));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(PUI_GameObjectives __instance, int ID, bool __runOriginal)
	{
		GameHooks.ProgressionObjectiveRemoved.RunAfter((__instance, ID), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, PUI_GameObjectives __instance, int ID)
	{
		if (__exception != null)
		{
			GameHooks.ProgressionObjectiveRemoved.RunFaulted((__instance, ID), __exception);
		}
		return __exception;
	}
}
