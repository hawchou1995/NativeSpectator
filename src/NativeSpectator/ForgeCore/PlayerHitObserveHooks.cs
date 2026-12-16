using System;
using Agents;
using HarmonyLib;

namespace ForgeCore;

internal static class PlayerHitObserveHooks
{
	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "OnIncomingDamage")]
	[HarmonyPrefix]
	[HarmonyPriority(0)]
	private static void Observe(Dam_PlayerDamageBase __instance, ref float damage, Agent sourceAgent, out HitState __state)
	{
		__state = default(HitState);
		PlayerHits.HitBefore hitBeforeCall = PlayerHits.HitBeforeCall;
		if (hitBeforeCall != null)
		{
			try
			{
				__state = hitBeforeCall(__instance, ref damage, sourceAgent);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-player-hit-observer-failed", "The player hit observer failed: " + ex);
			}
		}
		try
		{
			PlayerHits.RunWatchers(__instance, damage, sourceAgent);
		}
		catch (Exception ex2)
		{
			Plugin.Logger.ErrorOnce("core-player-hit-watcher-failed", "A player hit watcher failed: " + ex2);
		}
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "OnIncomingDamage")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void Observed(Dam_PlayerDamageBase __instance, Agent sourceAgent, HitState __state)
	{
		Action<Dam_PlayerDamageBase, Agent, HitState> hitAfter = PlayerHits.HitAfter;
		if (hitAfter == null)
		{
			return;
		}
		try
		{
			hitAfter(__instance, sourceAgent, __state);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-player-hit-observer-failed", "The player hit observer failed: " + ex);
		}
	}

	[HarmonyPatch(typeof(Dam_PlayerDamageBase), "OnIncomingDamage")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, HitState __state)
	{
		if (__exception == null)
		{
			return null;
		}
		try
		{
			PlayerHits.HitFaulted?.Invoke(__state);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-player-hit-observer-failed", "The player hit observer failed: " + ex);
		}
		return __exception;
	}
}
