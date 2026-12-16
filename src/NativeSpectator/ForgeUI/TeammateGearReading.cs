using System;
using System.Collections.Generic;
using Gear;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeUI;

internal static class TeammateGearReading
{
	private const float IconRetry = 3f;

	private static readonly Dictionary<uint, (Sprite? Icon, float Next)> Icons = new Dictionary<uint, (Sprite, float)>();

	private static readonly Dictionary<IntPtr, (Item Instance, Sprite? Icon, bool Infinite)> Guns = new Dictionary<IntPtr, (Item, Sprite, bool)>();

	private static readonly Dictionary<IntPtr, (Item Instance, ResourcePackKind Kind)> Packs = new Dictionary<IntPtr, (Item, ResourcePackKind)>();

	private static readonly HashSet<uint> MissingLogged = new HashSet<uint>();

	private static bool _packKindLogged;

	internal static TeammateGear Of(SNet_Player? owner)
	{
		if (owner == null)
		{
			return default(TeammateGear);
		}
		try
		{
			if (!PlayerBackpackManager.TryGetBackpack(owner, out var backpack) || backpack == null)
			{
				return default(TeammateGear);
			}
			PlayerAmmoStorage ammoStorage = backpack.AmmoStorage;
			int uses;
			ResourcePackKind pack = PackOf(backpack, ammoStorage, out uses);
			BackpackItem backpackItem = Loaded(backpack, InventorySlot.Consumable);
			int val = ((backpackItem != null && ammoStorage?.ConsumableAmmo != null) ? ammoStorage.ConsumableAmmo.BulletsInPack : 0);
			return new TeammateGear(Gun(backpack, ammoStorage, InventorySlot.GearStandard), Gun(backpack, ammoStorage, InventorySlot.GearSpecial), Gun(backpack, ammoStorage, InventorySlot.GearClass), pack, uses, (backpackItem != null) ? ItemModelIcons.Of(backpackItem.Instance) : null, Math.Max(0, val));
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-teammate-gear-could-not-be-read", "A teammate's gear could not be read; the cards show none for now: " + ex);
			return default(TeammateGear);
		}
	}

	private static BackpackItem? Loaded(PlayerBackpack pack, InventorySlot slot)
	{
		if (!pack.TryGetBackpackItem(slot, out var backpackItem) || backpackItem == null || !backpackItem.IsLoaded || !(backpackItem.Instance != null))
		{
			return null;
		}
		return backpackItem;
	}

	private static bool Same(Item kept, Item now)
	{
		if (kept != null && !kept.WasCollected)
		{
			return kept.Pointer == now.Pointer;
		}
		return false;
	}

	private static TeammateItem Gun(PlayerBackpack pack, PlayerAmmoStorage? storage, InventorySlot slot)
	{
		BackpackItem backpackItem = Loaded(pack, slot);
		if (backpackItem == null)
		{
			return default(TeammateItem);
		}
		Item instance = backpackItem.Instance;
		if (!Guns.TryGetValue(instance.Pointer, out (Item, Sprite, bool) value) || !Same(value.Item1, instance) || value.Item2 == null)
		{
			ItemEquippable itemEquippable = instance.TryCast<ItemEquippable>();
			value = (instance, IconOf(backpackItem.GearIDRange), itemEquippable != null && itemEquippable.AmmoType == AmmoType.None);
			if (Guns.Count >= 256)
			{
				Guns.Clear();
			}
			Guns[instance.Pointer] = value;
		}
		bool item = value.Item3;
		float ammo = -1f;
		if (!item && storage != null)
		{
			InventorySlotAmmo inventorySlotAmmo = storage.GetInventorySlotAmmo(slot);
			if (inventorySlotAmmo != null && inventorySlotAmmo.AmmoMaxCap > 0f)
			{
				ammo = Ease.Clamp01(inventorySlotAmmo.BulletsRelInPack);
			}
		}
		return new TeammateItem(value.Item2, ammo, item);
	}

	private static ResourcePackKind PackOf(PlayerBackpack pack, PlayerAmmoStorage? storage, out int uses)
	{
		uses = 0;
		BackpackItem backpackItem = Loaded(pack, InventorySlot.ResourcePack);
		if (backpackItem == null)
		{
			return ResourcePackKind.None;
		}
		uses = ((storage?.ResourcePackAmmo != null) ? Math.Max(0, storage.ResourcePackAmmo.BulletsInPack) : 0);
		if (Packs.TryGetValue(backpackItem.Instance.Pointer, out (Item, ResourcePackKind) value) && Same(value.Item1, backpackItem.Instance))
		{
			return value.Item2;
		}
		ResourcePackKind resourcePackKind = ReadPackKind(backpackItem);
		if (Packs.Count >= 256)
		{
			Packs.Clear();
		}
		Packs[backpackItem.Instance.Pointer] = (backpackItem.Instance, resourcePackKind);
		return resourcePackKind;
	}

	private static ResourcePackKind ReadPackKind(BackpackItem item)
	{
		ResourcePackFirstPerson resourcePackFirstPerson = item.Instance.TryCast<ResourcePackFirstPerson>();
		if (resourcePackFirstPerson == null)
		{
			if (!_packKindLogged)
			{
				_packKindLogged = true;
				Plugin.Error("ui-teammate-pack-kind-unknown", "A teammate's resource pack is not the game's pack item (" + item.Instance.GetType().Name + "); its kind is not shown.");
			}
			return ResourcePackKind.None;
		}
		return KindOf(resourcePackFirstPerson.m_packType);
	}

	internal static ResourcePackKind KindOf(eResourceContainerSpawnType type)
	{
		return type switch
		{
			eResourceContainerSpawnType.Health => ResourcePackKind.Medi,
			eResourceContainerSpawnType.AmmoWeapon => ResourcePackKind.Ammo,
			eResourceContainerSpawnType.AmmoTool => ResourcePackKind.Tool,
			eResourceContainerSpawnType.Disinfection => ResourcePackKind.Disinfection,
			_ => ResourcePackKind.None,
		};
	}

	private static Sprite? IconOf(GearIDRange? range)
	{
		if (range == null)
		{
			return null;
		}
		uint checksum = range.GetChecksum();
		float unscaledTime = Time.unscaledTime;
		if (Icons.TryGetValue(checksum, out (Sprite, float) value) && ((value.Item1 != null) ? (value.Item1.texture != null) : (unscaledTime < value.Item2)))
		{
			return value.Item1;
		}
		Sprite icon;
		Sprite sprite = (GearIcons.TryGetDrawn(checksum, out icon) ? icon : null);
		Icons[checksum] = (sprite, unscaledTime + 3f);
		if (sprite == null && MissingLogged.Add(checksum))
		{
			Plugin.Error("ui-teammate-gear-icon-missing", "The game has no icon for a teammate's gear " + checksum + "; its cell shows no picture until the game draws one.");
		}
		return sprite;
	}
}
