using System;
using Gear;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;

namespace ForgeCore;

internal static class GearOfferHooks
{
	[HarmonyPatch(typeof(GearManager), "GetAllGearForSlot")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void Offered(InventorySlot slot, ref Il2CppReferenceArray<GearIDRange> __result)
	{
		try
		{
			Il2CppReferenceArray<GearIDRange> il2CppReferenceArray = Gear.Project(slot, __result);
			if (il2CppReferenceArray != null)
			{
				__result = il2CppReferenceArray;
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-gear-offer-hook-failed", "Projecting the gear offer failed; the game's offer stands: " + ex);
		}
	}

	[HarmonyPatch(typeof(PlayerBackpackManager), "EquipLocalGear")]
	[HarmonyPrefix]
	[HarmonyPriority(0)]
	private static bool Equipping(ref GearIDRange gearSetup)
	{
		if (gearSetup == null)
		{
			return true;
		}
		try
		{
			GearIDRange gearIDRange = Gear.Admit(gearSetup);
			if (gearIDRange == null)
			{
				return false;
			}
			gearSetup = gearIDRange;
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-gear-admission-hook-failed", "Ruling on a local gear choice failed; the choice stands: " + ex);
			return true;
		}
	}
}
