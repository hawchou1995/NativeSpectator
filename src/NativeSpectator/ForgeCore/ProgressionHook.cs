using System;
using HarmonyLib;

namespace ForgeCore;

internal static class ProgressionHook
{
	[HarmonyPatch(typeof(RundownManager), "UpdateRundownProgression")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Answer(RundownManager __instance, string __0, bool __1)
	{
		try
		{
			return !Progression.Request(__instance, __0, __1);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-progression-supply-failed", "Local progress could not be handed to the game; the request goes to the game's drop server: " + ex);
			return true;
		}
	}
}
