using System;
using Agents;
using HarmonyLib;

namespace ForgeCore;

internal static class PlayerHitRedirectHook
{
	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "OnIncomingDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Redirect(Dam_PlayerDamageBase __instance, ref float damage, Agent sourceAgent)
	{
		try
		{
			damage = PlayerHits.RedirectDamage(__instance, damage, sourceAgent);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-player-hit-redirect-failed", "A player hit redirect failed: " + ex);
		}
	}
}
