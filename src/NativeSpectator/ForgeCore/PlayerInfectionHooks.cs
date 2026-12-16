using System;
using HarmonyLib;

namespace ForgeCore;

internal static class PlayerInfectionHooks
{
	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ModifyInfection")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool InfectionBefore(Dam_PlayerDamageBase __instance, pInfection data, out float __state)
	{
		__state = float.NaN;
		try
		{
			Func<Dam_PlayerDamageBase, float> infectionBefore = PlayerHits.InfectionBefore;
			if (infectionBefore != null)
			{
				__state = infectionBefore(__instance);
			}
			return PlayerHits.AllowInfection(__instance, data);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-player-infection-hook-failed", "A player infection hook failed: " + ex);
			return true;
		}
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "ModifyInfection")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void InfectionAfter(Dam_PlayerDamageBase __instance, pInfection data, float __state)
	{
		try
		{
			PlayerHits.InfectionAfter?.Invoke(__instance, data, __state);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-player-infection-observer-failed", "The player infection observer failed: " + ex);
		}
	}
}
