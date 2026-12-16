using System.Collections.Generic;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;

namespace ForgeUI;

internal static class WeaponListHidden
{
	private static readonly HashSet<uint> Ids = new HashSet<uint>();

	internal static void Add(uint id)
	{
		PatchGroups.Ensure(PatchGroup.ListCalls);
		Ids.Add(id);
	}

	private static bool Own(PUI_Inventory inventory)
	{
		if (Ids.Count == 0)
		{
			return false;
		}
		PUI_Inventory pUI_Inventory = GuiManager.PlayerLayer?.Inventory;
		if (pUI_Inventory != null)
		{
			return pUI_Inventory.Pointer == inventory.Pointer;
		}
		return false;
	}

	private static bool Hidden(BackpackItem? item)
	{
		if (item != null)
		{
			return Ids.Contains(item.ItemID);
		}
		return false;
	}

	private static bool HiddenIn(InventorySlot slot)
	{
		if (Players.Local != null)
		{
			PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
			if (localBackpack != null && localBackpack.TryGetBackpackItem(slot, out var backpackItem))
			{
				return Hidden(backpackItem);
			}
		}
		return false;
	}

	internal static bool HoldsAll(PUI_Inventory inventory)
	{
		if (Own(inventory))
		{
			return Holding(inventory);
		}
		return false;
	}

	internal static bool Holds(PUI_Inventory inventory, BackpackItem item)
	{
		if (Own(inventory))
		{
			return Hidden(item);
		}
		return false;
	}

	internal static bool HoldsSlot(PUI_Inventory inventory, InventorySlot slot)
	{
		if (Own(inventory))
		{
			return HiddenIn(slot);
		}
		return false;
	}

	private static bool Holding(PUI_Inventory inventory)
	{
		Il2CppStructArray<InventorySlot> slotGUIOrder = inventory.m_slotGUIOrder;
		if (slotGUIOrder == null)
		{
			return false;
		}
		for (int i = 0; i < slotGUIOrder.Length; i++)
		{
			if (HiddenIn(slotGUIOrder[i]))
			{
				return true;
			}
		}
		return false;
	}
}
