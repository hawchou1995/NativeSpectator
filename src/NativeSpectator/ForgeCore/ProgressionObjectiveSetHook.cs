using System;
using HarmonyLib;
using Il2CppSystem;

namespace ForgeCore;

[HarmonyPatch(typeof(PUI_GameObjectives), "SetProgressionObjective")]
internal static class ProgressionObjectiveSetHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(PUI_GameObjectives __instance, int ID, Il2CppSystem.Func<string> getHeaderText, Il2CppSystem.Func<string> getSubObjtext)
	{
		GameHooks.ProgressionObjectiveSet.RunBefore((__instance, ID, getHeaderText, getSubObjtext));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(PUI_GameObjectives __instance, int ID, Il2CppSystem.Func<string> getHeaderText, Il2CppSystem.Func<string> getSubObjtext, bool __runOriginal)
	{
		GameHooks.ProgressionObjectiveSet.RunAfter((__instance, ID, getHeaderText, getSubObjtext), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static System.Exception? Faulted(System.Exception? __exception, PUI_GameObjectives __instance, int ID, Il2CppSystem.Func<string> getHeaderText, Il2CppSystem.Func<string> getSubObjtext)
	{
		if (__exception != null)
		{
			GameHooks.ProgressionObjectiveSet.RunFaulted((__instance, ID, getHeaderText, getSubObjtext), __exception);
		}
		return __exception;
	}
}
