using System;
using HarmonyLib;
using Player;

namespace ForgeUI;

internal static class InventoryListCalls
{
	[PatchGroup(PatchGroup.ListCalls)]
	[HarmonyPatch(typeof(PUI_Inventory), "UpdateAllSlots")]
	private static class AllSlots
	{
		private static bool Prefix(PUI_Inventory __instance)
		{
			try
			{
				return !WeaponListHidden.HoldsAll(__instance);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-holding-weapon-list-hidden-item-failed", "Holding the weapon list for a hidden item failed: " + ex);
				return true;
			}
		}

		private static void Postfix()
		{
			Named();
		}
	}

	[PatchGroup(PatchGroup.ListCalls)]
	[HarmonyPatch(typeof(PUI_Inventory), "UpdateInfoForItem")]
	private static class ItemInfo
	{
		private static bool Prefix(PUI_Inventory __instance, BackpackItem bpItem)
		{
			return !WeaponListHidden.Holds(__instance, bpItem);
		}

		private static void Postfix(PUI_Inventory __instance)
		{
			if (PatchGroups.Has(PatchGroup.Inventory))
			{
				UIKit.InventoryReading.MarkNamesDirty();
			}
			if (PatchGroups.Has(PatchGroup.GearNames))
			{
				GearNames.ListRowsNamed(__instance);
			}
			Named();
		}
	}

	[PatchGroup(PatchGroup.ListCalls)]
	[HarmonyPatch(typeof(PUI_Inventory), "UpdateAmmoForItem")]
	private static class ItemAmmo
	{
		private static bool Prefix(PUI_Inventory __instance, BackpackItem bpItem)
		{
			return !WeaponListHidden.Holds(__instance, bpItem);
		}

		private static void Postfix()
		{
			Counted();
		}
	}

	[PatchGroup(PatchGroup.ListCalls)]
	[HarmonyPatch(typeof(PUI_Inventory), "SetSlotAmmo")]
	private static class SlotAmmo
	{
		private static bool Prefix(PUI_Inventory __instance, InventorySlot slot)
		{
			try
			{
				return !WeaponListHidden.HoldsSlot(__instance, slot);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-holding-weapon-lists-counts-hidden-item", "Holding the weapon list's counts for a hidden item failed: " + ex);
				return true;
			}
		}

		private static void Postfix()
		{
			Counted();
		}
	}

	private static void Named()
	{
		if (PatchGroups.Has(PatchGroup.GearNames))
		{
			GearNames.ListSlotNamed();
		}
	}

	private static void Counted()
	{
		if (PatchGroups.Has(PatchGroup.Inventory))
		{
			UIKit.InventoryReading.MarkNumbersDirty();
		}
	}
}
