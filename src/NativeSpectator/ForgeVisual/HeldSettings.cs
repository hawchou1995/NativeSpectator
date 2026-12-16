using System;
using System.Collections.Generic;
using FirstPersonItem;
using GameData;
using Gear;

namespace ForgeVisual;

public static class HeldSettings
{
	private sealed class Worn
	{
		internal ItemEquippable Item;

		internal string Key = "";

		internal string Change = "";

		internal ItemFPSSettingsDataBlock? Settings;

		internal ItemFPSSettingsDataBlock? SettingsCopy;

		internal GearPartHolder? Holder;

		internal GearSightPartDataBlock? Sight;

		internal GearSightPartDataBlock? SightCopy;
	}

	private static readonly Dictionary<IntPtr, Worn> ByItem = new Dictionary<IntPtr, Worn>();

	private static readonly Dictionary<(IntPtr Block, string Key), ItemFPSSettingsDataBlock> SettingsCopies = new Dictionary<(IntPtr, string), ItemFPSSettingsDataBlock>();

	private static readonly Dictionary<(IntPtr Block, int Item, int World), GearSightPartDataBlock> SightCopies = new Dictionary<(IntPtr, int, int), GearSightPartDataBlock>();

	private static readonly HashSet<IntPtr> Copies = new HashSet<IntPtr>();

	public static ItemFPSSettingsDataBlock? Settings(ItemEquippable item)
	{
		return item.m_itemFPSSettingsForGear ?? item.m_itemFPSSettingsForItem;
	}

	public static bool Wears(ItemEquippable item, string key)
	{
		if (ByItem.TryGetValue(item.Pointer, out Worn value) && value.Key == key && Live(value))
		{
			ItemFPSSettingsDataBlock itemFPSSettingsDataBlock = Settings(item);
			if (itemFPSSettingsDataBlock != null)
			{
				IntPtr pointer = itemFPSSettingsDataBlock.Pointer;
				IntPtr? obj = value.SettingsCopy?.Pointer;
				return pointer == obj;
			}
		}
		return false;
	}

	public static void Wear(ItemEquippable item, string key, Action<ItemFPSSettingsDataBlock, ItemFPSSettingsDataBlock>? edit, int aimItemFov = 0, int aimWorldFov = 0)
	{
		if (item == null)
		{
			throw new ArgumentNullException("item");
		}
		if (aimItemFov < 0 || aimWorldFov < 0)
		{
			throw new ArgumentOutOfRangeException((aimItemFov < 0) ? "aimItemFov" : "aimWorldFov", "An aim field of view is 0 (the game's) or above.");
		}
		string text = key + "|" + aimItemFov + "|" + aimWorldFov;
		List<IntPtr> list = null;
		foreach (var (intPtr2, worn2) in ByItem)
		{
			if (intPtr2 != item.Pointer && !Live(worn2))
			{
				(list ?? (list = new List<IntPtr>())).Add(intPtr2);
			}
		}
		if (list != null)
		{
			foreach (IntPtr item2 in list)
			{
				ByItem.Remove(item2);
			}
		}
		if (ByItem.TryGetValue(item.Pointer, out Worn value))
		{
			if (value.Change == text && Live(value))
			{
				ItemFPSSettingsDataBlock itemFPSSettingsDataBlock = Settings(item);
				if (itemFPSSettingsDataBlock != null)
				{
					IntPtr pointer = itemFPSSettingsDataBlock.Pointer;
					IntPtr? obj = value.SettingsCopy?.Pointer;
					if (pointer == obj)
					{
						return;
					}
				}
			}
			Restore(item);
		}
		ItemFPSSettingsDataBlock itemFPSSettingsDataBlock2 = Settings(item);
		if (itemFPSSettingsDataBlock2 == null)
		{
			return;
		}
		value = new Worn
		{
			Item = item,
			Key = key,
			Change = text,
			Settings = itemFPSSettingsDataBlock2
		};
		if (!SettingsCopies.TryGetValue((itemFPSSettingsDataBlock2.Pointer, text), out ItemFPSSettingsDataBlock value2))
		{
			value2 = itemFPSSettingsDataBlock2.MemberwiseClone().Cast<ItemFPSSettingsDataBlock>();
			edit?.Invoke(itemFPSSettingsDataBlock2, value2);
			if (aimItemFov > 0)
			{
				value2.ItemCameraFOVZoom = aimItemFov;
			}
			if (aimWorldFov > 0)
			{
				value2.LookCameraFOVZoom = aimWorldFov;
			}
			SettingsCopies[(itemFPSSettingsDataBlock2.Pointer, text)] = value2;
			Copies.Add(value2.Pointer);
		}
		value.SettingsCopy = value2;
		item.SetItemFPSSettingsForGear(value2);
		GearPartHolder gearPartHolder = item.GearPartHolder;
		if ((aimItemFov > 0 || aimWorldFov > 0) && gearPartHolder != null)
		{
			GearSightPartDataBlock sightData = gearPartHolder.SightData;
			if (sightData != null && sightData.SightProperties != null)
			{
				if (!SightCopies.TryGetValue((sightData.Pointer, aimItemFov, aimWorldFov), out GearSightPartDataBlock value3))
				{
					value3 = sightData.MemberwiseClone().Cast<GearSightPartDataBlock>();
					GearSightPartProperties gearSightPartProperties = sightData.SightProperties.MemberwiseClone().Cast<GearSightPartProperties>();
					if (aimItemFov > 0)
					{
						gearSightPartProperties.GearFovZoom = aimItemFov;
					}
					if (aimWorldFov > 0)
					{
						gearSightPartProperties.WorldFovZoom = aimWorldFov;
					}
					value3.SightProperties = gearSightPartProperties;
					SightCopies[(sightData.Pointer, aimItemFov, aimWorldFov)] = value3;
					Copies.Add(value3.Pointer);
				}
				value.Holder = gearPartHolder;
				value.Sight = sightData;
				value.SightCopy = value3;
				gearPartHolder.SightData = value3;
			}
		}
		ByItem[item.Pointer] = value;
		Resettle(item);
	}

	public static void Restore(ItemEquippable item)
	{
		if (item == null || !ByItem.Remove(item.Pointer, out Worn value) || item.WasCollected)
		{
			return;
		}
		if (value.Settings != null)
		{
			ItemFPSSettingsDataBlock itemFPSSettingsDataBlock = Settings(item);
			if (itemFPSSettingsDataBlock != null && Copies.Contains(itemFPSSettingsDataBlock.Pointer))
			{
				item.SetItemFPSSettingsForGear(value.Settings);
				Resettle(item);
			}
		}
		if (value.Holder != null && !value.Holder.WasCollected)
		{
			GearSightPartDataBlock sightData = value.Holder.SightData;
			if (sightData != null && Copies.Contains(sightData.Pointer))
			{
				value.Holder.SightData = value.Sight;
			}
		}
	}

	private static bool Live(Worn worn)
	{
		if (worn.Item != null)
		{
			return !worn.Item.WasCollected;
		}
		return false;
	}

	internal static void Resettle(ItemEquippable item)
	{
		if (item.IsFirstPerson)
		{
			FirstPersonItemHolder firstPersonItemHolder = ((item.Owner != null) ? item.Owner.FPItemHolder : null);
			if (!(firstPersonItemHolder == null) && !(firstPersonItemHolder.WieldedItem == null) && !(firstPersonItemHolder.WieldedItem.Pointer != item.Pointer) && firstPersonItemHolder.m_currentState == FPItemStateName.Hip)
			{
				firstPersonItemHolder.m_itemStates[1].Cast<FPIS_Hip>().SetupWieldedItem();
			}
		}
	}
}
