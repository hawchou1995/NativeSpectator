using System;
using System.Collections.Generic;
using Gear;
using Il2CppSystem.Collections;
using Player;

namespace ForgeCore;

public static class LoanedGun
{
	private static bool _swapping;

	private static bool _matched;

	private static bool _finishing;

	private static bool _endWatched;

	private static IntPtr _swappedFrom;

	private static readonly List<(IntPtr Holder, IEnumerator Parts)> Assembling = new List<(IntPtr, IEnumerator)>();

	public static bool TryLocalSpecial(out PlayerBackpack backpack, out BackpackItem? item)
	{
		backpack = PlayerBackpackManager.LocalBackpack;
		item = null;
		if (backpack != null && backpack.TryGetBackpackItem(InventorySlot.GearSpecial, out item))
		{
			return item != null;
		}
		return false;
	}

	public static bool Settled(BackpackItem item, out BulletWeapon? weapon)
	{
		weapon = item.Instance?.TryCast<BulletWeapon>();
		if (item.IsLoaded && weapon != null && !weapon.WasCollected && weapon.ArchetypeData != null)
		{
			return item.GearIDRange != null;
		}
		return false;
	}

	public static void OwnLeaves()
	{
		if (!TryLocalSpecial(out PlayerBackpack backpack, out BackpackItem _))
		{
			throw new InvalidOperationException("The special slot is not readable.");
		}
		PlayerAmmoStorage ammoStorage = backpack.AmmoStorage;
		Gear.SpecialSlot.OwnLeaves((int)ammoStorage.GetClipAmmoFromSlot(InventorySlot.GearSpecial), ammoStorage.SpecialAmmo.AmmoInPack);
	}

	public static void Require(GearIDRange range)
	{
		GearAssetReading gearAssetReading = Gear.Prepare(range);
		if (gearAssetReading.Status != 0)
		{
			throw new InvalidOperationException("Native weapon effects are not ready (" + gearAssetReading.Status.ToString() + "): " + gearAssetReading.Detail);
		}
	}

	public static void Equip(GearIDRange range)
	{
		BeginSwap();
		GearAssetReading gearAssetReading = Gear.EquipLocal(range);
		if (gearAssetReading.Status != 0)
		{
			EndSwap();
			throw new InvalidOperationException("Native weapon effects are not ready (" + gearAssetReading.Status.ToString() + "): " + gearAssetReading.Detail);
		}
	}

	public static bool EquipOwn()
	{
		OwnSpecialWeapon own = Gear.SpecialSlot.Own;
		if (own == null)
		{
			return false;
		}
		Equip(new GearIDRange(own.GearJson));
		return true;
	}

	private static void BeginSwap()
	{
		Patches.Ensure("Gear.Parts", typeof(GearPartsStartedHook));
		if (!_endWatched)
		{
			_endWatched = true;
			GameEvents.LevelEnded += EndSwap;
		}
		_swappedFrom = ((TryLocalSpecial(out PlayerBackpack _, out BackpackItem item) && item.Instance != null) ? item.Instance.Pointer : IntPtr.Zero);
		Assembling.Clear();
		_matched = false;
		_swapping = true;
	}

	public static void EndSwap()
	{
		_swapping = false;
		Assembling.Clear();
	}

	public static void FinishParts(BackpackItem item, int maxSteps = 256)
	{
		if (!_swapping)
		{
			return;
		}
		Item instance = item.Instance;
		if (instance == null || instance.WasCollected || instance.Pointer == _swappedFrom)
		{
			return;
		}
		GearPartHolder gearPartHolder = instance.TryCast<ItemEquippable>()?.GearPartHolder;
		if (gearPartHolder == null)
		{
			return;
		}
		for (int num = Assembling.Count - 1; num >= 0; num--)
		{
			var (intPtr, enumerator) = Assembling[num];
			if (intPtr != gearPartHolder.Pointer)
			{
				continue;
			}
			_matched = true;
			_finishing = true;
			int num2;
			try
			{
				num2 = GearAssembly.Run(enumerator.MoveNext, maxSteps);
			}
			catch (Exception ex)
			{
				Assembling.RemoveAt(num);
				Plugin.Logger.ErrorOnce("core-finishing-new-guns-parts-at-once", "Finishing the new gun's parts at once failed; the game assembles the rest: " + ex);
				continue;
			}
			finally
			{
				_finishing = false;
			}
			if (num2 >= 0)
			{
				Assembling.RemoveAt(num);
			}
			else if (maxSteps >= 256)
			{
				Assembling.RemoveAt(num);
				Plugin.Logger.ErrorOnce("core-new-guns-part-spawner-still-ran", "The new gun's part spawner still ran after " + 256 + " steps; the game assembles the rest.");
			}
		}
		if (item.IsLoaded)
		{
			if (!_matched)
			{
				Plugin.Logger.ErrorOnce("core-new-guns-part-spawner-not-captured", "The new gun's part spawner was not captured; its parts were assembled at the game's own pace (one per frame).");
			}
			EndSwap();
		}
	}

	internal static void PartsStepped(GearPartSpawner spawner, GearPartSpawner._SpawnAllParts_d__15 step, bool more)
	{
		if (!_swapping || _finishing)
		{
			return;
		}
		IEnumerator enumerator = step.Cast<IEnumerator>();
		for (int num = Assembling.Count - 1; num >= 0; num--)
		{
			if (!(Assembling[num].Parts.Pointer != enumerator.Pointer))
			{
				if (!more)
				{
					Assembling.RemoveAt(num);
				}
				return;
			}
		}
		GearPartHolder holder = spawner.m_holder;
		if (more && holder != null)
		{
			Assembling.Add((holder.Pointer, enumerator));
		}
	}
}
