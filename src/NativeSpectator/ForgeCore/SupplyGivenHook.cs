using System;
using HarmonyLib;
using Player;

namespace ForgeCore;

internal static class SupplyGivenHook
{
	[HarmonyPatch(typeof(PlayerAgent), "GiveHealth")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void HealthBefore(PlayerAgent __instance, PlayerAgent giverAgent, float amountRel)
	{
		GameHooks.SupplyGiven.RunBefore(Health(__instance, giverAgent, amountRel));
	}

	[HarmonyPatch(typeof(PlayerAgent), "GiveHealth")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void HealthAfter(PlayerAgent __instance, PlayerAgent giverAgent, float amountRel, bool __runOriginal)
	{
		GameHooks.SupplyGiven.RunAfter(Health(__instance, giverAgent, amountRel), __runOriginal);
	}

	[HarmonyPatch(typeof(PlayerAgent), "GiveHealth")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? HealthFaulted(Exception? __exception, PlayerAgent __instance, PlayerAgent giverAgent, float amountRel)
	{
		return Faulted(__exception, Health(__instance, giverAgent, amountRel));
	}

	[HarmonyPatch(typeof(PlayerAgent), "GiveAmmoRel")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void AmmoBefore(PlayerAgent __instance, PlayerAgent giverAgent, float ammoStandardRel, float ammoSpecialRel, float ammoClassRel)
	{
		GameHooks.SupplyGiven.RunBefore(new SupplyGift(__instance, giverAgent, SupplyKind.Ammunition, ammoStandardRel, ammoSpecialRel, ammoClassRel));
	}

	[HarmonyPatch(typeof(PlayerAgent), "GiveAmmoRel")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void AmmoAfter(PlayerAgent __instance, PlayerAgent giverAgent, float ammoStandardRel, float ammoSpecialRel, float ammoClassRel, bool __runOriginal)
	{
		GameHooks.SupplyGiven.RunAfter(new SupplyGift(__instance, giverAgent, SupplyKind.Ammunition, ammoStandardRel, ammoSpecialRel, ammoClassRel), __runOriginal);
	}

	[HarmonyPatch(typeof(PlayerAgent), "GiveAmmoRel")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? AmmoFaulted(Exception? __exception, PlayerAgent __instance, PlayerAgent giverAgent, float ammoStandardRel, float ammoSpecialRel, float ammoClassRel)
	{
		return Faulted(__exception, new SupplyGift(__instance, giverAgent, SupplyKind.Ammunition, ammoStandardRel, ammoSpecialRel, ammoClassRel));
	}

	[HarmonyPatch(typeof(PlayerAgent), "GiveDisinfection")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void CureBefore(PlayerAgent __instance, PlayerAgent giverAgent, float amountRel)
	{
		GameHooks.SupplyGiven.RunBefore(Cure(__instance, giverAgent, amountRel));
	}

	[HarmonyPatch(typeof(PlayerAgent), "GiveDisinfection")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void CureAfter(PlayerAgent __instance, PlayerAgent giverAgent, float amountRel, bool __runOriginal)
	{
		GameHooks.SupplyGiven.RunAfter(Cure(__instance, giverAgent, amountRel), __runOriginal);
	}

	[HarmonyPatch(typeof(PlayerAgent), "GiveDisinfection")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? CureFaulted(Exception? __exception, PlayerAgent __instance, PlayerAgent giverAgent, float amountRel)
	{
		return Faulted(__exception, Cure(__instance, giverAgent, amountRel));
	}

	private static SupplyGift Health(PlayerAgent receiver, PlayerAgent giver, float rel)
	{
		return new SupplyGift(receiver, giver, SupplyKind.Health, rel, 0f, 0f);
	}

	private static SupplyGift Cure(PlayerAgent receiver, PlayerAgent giver, float rel)
	{
		return new SupplyGift(receiver, giver, SupplyKind.Disinfection, rel, 0f, 0f);
	}

	private static Exception? Faulted(Exception? error, SupplyGift call)
	{
		if (error != null)
		{
			GameHooks.SupplyGiven.RunFaulted(call, error);
		}
		return error;
	}
}
