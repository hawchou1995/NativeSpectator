using System;
using HarmonyLib;
using Player;
using SNetwork;

namespace ForgeCore;

internal static class SpecialSlotHooks
{
	[HarmonyPatch(typeof(PlayerAmmoStorage), "PickupAmmo")]
	[HarmonyPrefix]
	private static void PickupPrefix(PlayerAmmoStorage __instance, AmmoType ammoType, out float __state)
	{
		__state = float.NaN;
		try
		{
			if (ammoType == AmmoType.Special && Redirects(__instance))
			{
				InventorySlotAmmo specialAmmo = __instance.SpecialAmmo;
				__state = specialAmmo.AmmoInPack;
				specialAmmo.AmmoInPack = SpecialSlot.Local.Own.Pool;
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-redirecting-special-ammunition-pickup-failed", "Redirecting a special ammunition pickup failed: " + ex);
		}
	}

	[HarmonyPatch(typeof(PlayerAmmoStorage), "PickupAmmo")]
	[HarmonyPostfix]
	private static void PickupPostfix(PlayerAmmoStorage __instance, float __state)
	{
		if (float.IsNaN(__state))
		{
			return;
		}
		try
		{
			SpecialSlot local = SpecialSlot.Local;
			InventorySlotAmmo specialAmmo = __instance.SpecialAmmo;
			local.Refilled(specialAmmo.AmmoInPack);
			specialAmmo.AmmoInPack = __state;
			__instance.UpdateSlotAmmoUI(InventorySlot.GearSpecial);
			PlayerBackpackManager.ForceLocalAmmoStorageUpdate();
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-restoring-slots-ammunition-after-redirected-pickup", "Restoring the slot's ammunition after a redirected pickup failed: " + ex);
		}
	}

	[HarmonyPatch(typeof(PlayerBackpackManager), "NeedWeaponAmmo")]
	[HarmonyPostfix]
	private static void NeedPostfix(SNet_Player player, ref bool __result)
	{
		try
		{
			if (!__result && !(player == null) && player.IsLocal)
			{
				PlayerAmmoStorage playerAmmoStorage = PlayerBackpackManager.LocalBackpack?.AmmoStorage;
				if (playerAmmoStorage != null && Redirects(playerAmmoStorage) && SpecialSlot.Local.Own.Pool < playerAmmoStorage.SpecialAmmo.AmmoMaxCap)
				{
					__result = true;
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-reading-own-special-weapons-need-ammunition", "Reading the own special weapon's need for ammunition failed: " + ex);
		}
	}

	private static bool Redirects(PlayerAmmoStorage storage)
	{
		if (!SpecialSlot.Local.RedirectsRefill)
		{
			return false;
		}
		PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
		if (localBackpack != null && localBackpack.AmmoStorage != null)
		{
			return localBackpack.AmmoStorage.Pointer == storage.Pointer;
		}
		return false;
	}

	internal static void CheckpointReached()
	{
		SpecialSlot.Local.CaptureCheckpoint();
	}

	internal static void CheckpointReloaded()
	{
		SpecialSlot.Local.RecallCheckpoint();
	}
}
