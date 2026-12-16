using Player;
using UnityEngine;

namespace ForgeCore;

public static class CarrySlot
{
	private static readonly InventorySlot[] Hands = new InventorySlot[4]
	{
		InventorySlot.GearStandard,
		InventorySlot.GearSpecial,
		InventorySlot.GearClass,
		InventorySlot.GearMelee
	};

	private const float AskEvery = 0.5f;

	private static InventorySlot _hand = InventorySlot.GearStandard;

	private static float _askAgainAt;

	private static float _dropAgainAt;

	public static bool? InHands { get; private set; }

	public static bool Pending { get; private set; }

	public static void Track(PlayerAgent agent)
	{
		PlayerInventoryBase inventory = agent.Inventory;
		PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
		if (inventory == null || localBackpack == null)
		{
			InHands = null;
			return;
		}
		InventorySlot wieldedSlot = inventory.WieldedSlot;
		if (wieldedSlot != InventorySlot.InLevelCarry)
		{
			_hand = wieldedSlot;
		}
		InHands = (HasItem(localBackpack, InventorySlot.InLevelCarry) ? new bool?(wieldedSlot == InventorySlot.InLevelCarry) : null);
	}

	public static void Toggle(PlayerAgent agent, float now)
	{
		PlayerInventoryBase inventory = agent.Inventory;
		PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
		if (inventory == null || localBackpack == null || now < _askAgainAt || !HasItem(localBackpack, InventorySlot.InLevelCarry))
		{
			return;
		}
		if (inventory.WieldedSlot != InventorySlot.InLevelCarry)
		{
			Wield(agent, InventorySlot.InLevelCarry, now);
			return;
		}
		if (HasItem(localBackpack, _hand))
		{
			Wield(agent, _hand, now);
			return;
		}
		InventorySlot[] hands = Hands;
		foreach (InventorySlot slot in hands)
		{
			if (HasItem(localBackpack, slot))
			{
				Wield(agent, slot, now);
				break;
			}
		}
	}

	public static bool OnBack(PlayerAgent? agent)
	{
		PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
		if (agent != null && localBackpack != null)
		{
			PlayerInventoryBase inventory = agent.Inventory;
			if ((object)inventory != null && inventory.WieldedSlot != InventorySlot.InLevelCarry)
			{
				return HasItem(localBackpack, InventorySlot.InLevelCarry);
			}
		}
		return false;
	}

	public static bool IsLocal(PlayerInventoryBase inventory)
	{
		PlayerInventoryBase playerInventoryBase = Players.Local?.Inventory;
		if ((object)playerInventoryBase != null)
		{
			return playerInventoryBase.Pointer == inventory.Pointer;
		}
		return false;
	}

	public static void GiveBack()
	{
		InHands = null;
		Pending = true;
		_askAgainAt = 0f;
	}

	public static void Settle(float now)
	{
		if (Pending)
		{
			PlayerAgent local = Players.Local;
			PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
			if (local == null || local.WasCollected || localBackpack == null || local.Inventory == null)
			{
				Pending = false;
			}
			else if (DropIfFallen(local, now) || !local.Alive || !HasItem(localBackpack, InventorySlot.InLevelCarry) || local.Inventory.WieldedSlot == InventorySlot.InLevelCarry)
			{
				Pending = false;
			}
			else if (now >= _askAgainAt)
			{
				Wield(local, InventorySlot.InLevelCarry, now);
			}
		}
	}

	public static bool DropIfFallen(PlayerAgent agent, float now)
	{
		if (now < _dropAgainAt || !Checkpoint.Settled || !OnBack(agent))
		{
			return false;
		}
		if (agent.Alive && Players.Motion(agent) != PlayerMotion.GrabbedByPouncer)
		{
			return false;
		}
		if (!PlayerBackpackManager.LocalBackpack.TryGetBackpackItem(InventorySlot.InLevelCarry, out var backpackItem) || backpackItem?.Instance == null)
		{
			return false;
		}
		_dropAgainAt = now + 1f;
		PlayerBackpackManager.WantToDropItem_Local(backpackItem.Instance.Get_pItemData(), agent.Position, agent.transform.rotation);
		return true;
	}

	public static uint ItemId(PlayerAgent agent)
	{
		if (agent.Owner == null || !PlayerBackpackManager.TryGetBackpack(agent.Owner, out var backpack) || backpack == null)
		{
			return 0u;
		}
		if (!backpack.TryGetBackpackItem(InventorySlot.InLevelCarry, out var backpackItem) || backpackItem == null || !backpackItem.IsLoaded)
		{
			return 0u;
		}
		return backpackItem.ItemID;
	}

	public static void ShowOnBack(PlayerAgent agent)
	{
		if (!agent.IsLocallyOwned && !(agent.Owner == null) && !(agent.Inventory == null))
		{
			PlayerInventorySynced playerInventorySynced = agent.Inventory.TryCast<PlayerInventorySynced>();
			if (!(playerInventorySynced == null) && playerInventorySynced.WieldedSlot != InventorySlot.InLevelCarry && PlayerBackpackManager.TryGetBackpack(agent.Owner, out var backpack) && backpack != null && backpack.TryGetBackpackItem(InventorySlot.InLevelCarry, out var backpackItem) && !(backpackItem?.Instance == null) && backpackItem.IsLoaded && !backpackItem.Instance.gameObject.activeSelf)
			{
				playerInventorySynced.PlaceAllBackpackItems();
			}
		}
	}

	public static bool SetPickupHold(Item item, float seconds)
	{
		Interact_Timed interact_Timed = item.TryCast<CarryItemPickup_Core>()?.m_interactComp?.TryCast<Interact_Timed>();
		if (interact_Timed == null)
		{
			return false;
		}
		interact_Timed.InteractDuration = Mathf.Max(seconds, 0.01f);
		return true;
	}

	private static bool HasItem(PlayerBackpack backpack, InventorySlot slot)
	{
		if (backpack.TryGetBackpackItem(slot, out var backpackItem) && backpackItem != null)
		{
			return backpackItem.IsLoaded;
		}
		return false;
	}

	private static void Wield(PlayerAgent agent, InventorySlot slot, float now)
	{
		_askAgainAt = now + 0.5f;
		agent.Sync.WantsToWieldSlot(slot);
	}
}
