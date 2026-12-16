using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(PUI_WardenIntel), "ShowPrioritySubObjectiveMessage")]
internal static class PrioritySubObjectiveShownHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(PUI_WardenIntel __instance, string lastSubObj, string newSubObj, bool isAdditional, float size, float duration, out IntelMessage __state)
	{
		__state = new IntelMessage(__instance, lastSubObj, newSubObj, isAdditional, size, duration);
		GameHooks.PrioritySubObjectiveShown.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(IntelMessage __state, bool __runOriginal)
	{
		GameHooks.PrioritySubObjectiveShown.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, IntelMessage __state)
	{
		if (__exception != null)
		{
			GameHooks.PrioritySubObjectiveShown.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
