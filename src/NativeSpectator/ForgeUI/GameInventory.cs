using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using ForgeCore;
using Gear;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using Player;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class GameInventory
{
	[PatchGroup(PatchGroup.Inventory)]
	[HarmonyPatch]
	private static class Names
	{
		private static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(PUI_InventoryItem), "SetState");
			yield return AccessTools.Method(typeof(PUI_InventoryItem), "SetIcon");
		}

		private static void Postfix()
		{
			UIKit.Inventory._names = true;
		}
	}

	[PatchGroup(PatchGroup.Inventory)]
	[HarmonyPatch]
	private static class Numbers
	{
		private static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(PUI_InventoryItem), "OnAmmoUpdated");
		}

		private static void Postfix()
		{
			UIKit.Inventory._numbers = true;
		}
	}

	[PatchGroup(PatchGroup.Inventory)]
	[HarmonyPatch]
	private static class Stamina
	{
		private static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(PUI_Inventory), "SetMeleeStamina");
		}

		private static void Postfix(float stamina)
		{
			UIKit.Inventory._stamina = Ease.Clamp01(stamina);
		}
	}

	[PatchGroup(PatchGroup.Inventory)]
	[HarmonyPatch(typeof(PUI_Inventory), "SetFlashLightIcon")]
	private static class FlashlightIcon
	{
		private static void Postfix(PUI_Inventory __instance, bool enabled)
		{
			PUI_Inventory pUI_Inventory = GuiManager.PlayerLayer?.Inventory;
			GameInventory inventory = UIKit.Inventory;
			if (!(pUI_Inventory == null) && !(pUI_Inventory.Pointer != __instance.Pointer) && inventory.Flashlight != enabled)
			{
				inventory.Flashlight = enabled;
				inventory.Bump();
			}
		}
	}

	[PatchGroup(PatchGroup.Inventory)]
	[HarmonyPatch(typeof(PlayerGuiLayer), "OnLevelCleanup")]
	private static class Cleanup
	{
		private static void Postfix()
		{
			UIKit.Inventory.Clear();
		}
	}

	private const int Max = 12;

	private const float CarryEvery = 0.1f;

	private const float KeysEvery = 1f;

	private readonly InventoryRow[] _rows = new InventoryRow[12];

	private readonly IntPtr[] _items = new IntPtr[12];

	private readonly string[] _keys = new string[13];

	private int _count;

	private bool _numbers;

	private bool _names;

	private bool _picturePending;

	private float _stamina = -1f;

	private float _nextCarry;

	private float _nextKeys;

	private IntPtr _carried;

	private bool _subscribed;

	private readonly SlotFacts[] _facts = new SlotFacts[12];

	private string _heldText = "∞";

	private int _heldTextFor = -2;

	private float _reloadFrom;

	private float _reloadFor;

	private SentryGunInstance? _sentry;

	private float _nextDropKey;

	public HeldMagazine Held { get; private set; } = HeldMagazine.Unlimited;

	public string HeldText => _heldText;

	public bool Aiming { get; private set; }

	public int Version { get; private set; }

	public int Count => _count;

	public bool Carrying { get; private set; }

	public string CarryName { get; private set; }

	public bool Flashlight { get; internal set; }

	public bool Reloading { get; private set; }

	public float ReloadProgress { get; private set; } = -1f;

	public float SentryAmmo { get; private set; } = -1f;

	public string CarryDropKey { get; private set; } = "";

	public event Action? Changed;

	internal GameInventory()
	{
		for (int i = 0; i < _keys.Length; i++)
		{
			_keys[i] = "";
		}
		CarryName = "";
	}

	public InventoryRow Row(int index)
	{
		if ((uint)index >= (uint)_count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		InventoryRow result = _rows[index];
		if (result.Slot != InventorySlot.GearMelee)
		{
			return result;
		}
		return result.WithStamina(_stamina);
	}

	internal void MarkNamesDirty()
	{
		_names = true;
	}

	internal void MarkNumbersDirty()
	{
		_numbers = true;
	}

	internal void ReadInFull()
	{
		_numbers = (_names = true);
	}

	internal void Tick()
	{
		float unscaledTime = Frame.UnscaledTime;
		bool flag = false;
		if (!_subscribed)
		{
			_subscribed = true;
			GameHooks.SentrySpawned.After(delegate((SentryGunInstance Sentry, pGearSpawnData Data) call, bool _)
			{
				SentrySpawned(call.Sentry, call.Data);
			});
		}
		try
		{
			ReadAim();
			ReadSentry();
			if (unscaledTime >= _nextCarry)
			{
				_nextCarry = unscaledTime + 0.1f;
				flag |= ReadCarry();
			}
			bool flag2 = unscaledTime >= _nextKeys;
			if (flag2)
			{
				_nextKeys = unscaledTime + 1f;
			}
			if (_numbers || _names || flag2)
			{
				bool flag3 = flag2 && _picturePending;
				_picturePending = false;
				flag |= Rebuild(_names || flag3, flag2);
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-reading-weapon-list-failed", "Reading the weapon list failed: " + ex);
		}
		_numbers = (_names = false);
		if (flag)
		{
			Bump();
		}
	}

	internal void Bump()
	{
		Version++;
		try
		{
			this.Changed?.Invoke();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-inventory-listener-failed", "An inventory listener failed: " + ex);
		}
	}

	private void ReadAim()
	{
		PlayerAgent local = Players.Local;
		PlayerInventoryBase playerInventoryBase = ((local != null && !local.WasCollected) ? local.Inventory : null);
		ItemEquippable itemEquippable = ((playerInventoryBase != null && !playerInventoryBase.WasCollected) ? playerInventoryBase.WieldedItem : null);
		bool flag = itemEquippable != null && !itemEquippable.WasCollected;
		Aiming = flag && itemEquippable.AimButtonHeld;
		bool flag2 = flag && itemEquippable.IsReloading;
		float gameTime = Frame.GameTime;
		if (flag2 && !Reloading)
		{
			_reloadFrom = gameTime;
			_reloadFor = itemEquippable.ReloadTime;
		}
		Reloading = flag2;
		ReloadProgress = ((!flag2) ? (-1f) : ((_reloadFor > 0f) ? Ease.Clamp01((gameTime - _reloadFrom) / _reloadFor) : 1f));
	}

	private void SentrySpawned(SentryGunInstance sentry, pGearSpawnData data)
	{
		try
		{
			PlayerAgent local = Players.Local;
			if (!(local == null) && !local.WasCollected && !(sentry == null) && !sentry.WasCollected && !ForgeCore.Gear.IsToolSlotKept(sentry.Pointer) && data.owner.TryGetPlayer(out var player) && player != null && local.Owner != null && player.Pointer == local.Owner.Pointer)
			{
				_sentry = sentry;
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-sentry-owner-unreadable", "A spawned sentry's owner could not be read; the weapon list shows no sentry row for it: " + ex);
		}
	}

	private void ReadSentry()
	{
		SentryGunInstance sentry = _sentry;
		if (sentry != null && !sentry.WasCollected)
		{
			PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
			if (localBackpack != null && localBackpack.IsDeployed(InventorySlot.GearClass))
			{
				float ammoMaxCap = sentry.AmmoMaxCap;
				SentryAmmo = ((ammoMaxCap > 0f) ? Ease.Clamp01(sentry.Ammo / ammoMaxCap) : (-1f));
				return;
			}
		}
		_sentry = null;
		SentryAmmo = -1f;
	}

	private void RefreshHeld()
	{
		HeldMagazine heldMagazine2 = (Held = HeldMagazine.Pick(_facts.AsSpan(0, _count)));
		int num = (heldMagazine2.Limited ? heldMagazine2.Clip : (-1));
		if (num != _heldTextFor)
		{
			_heldTextFor = num;
			_heldText = (heldMagazine2.Limited ? num.ToString(CultureInfo.InvariantCulture) : "∞");
		}
	}

	private bool ReadCarry()
	{
		PlayerAgent local = Players.Local;
		PlayerInventoryBase playerInventoryBase = ((local != null && !local.WasCollected) ? local.Inventory : null);
		Item item = null;
		if (playerInventoryBase != null && playerInventoryBase.WieldedSlot == InventorySlot.InLevelCarry)
		{
			item = playerInventoryBase.WieldedItem;
		}
		else if (local != null)
		{
			PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
			if (localBackpack != null && localBackpack.TryGetBackpackItem(InventorySlot.InLevelCarry, out var backpackItem) && backpackItem != null && backpackItem.IsLoaded)
			{
				item = backpackItem.Instance;
			}
		}
		if (item != null && item.WasCollected)
		{
			item = null;
		}
		bool flag = item != null;
		IntPtr intPtr = ((item != null) ? item.Pointer : IntPtr.Zero);
		bool flag2 = flag && Frame.UnscaledTime >= _nextDropKey;
		if (flag == Carrying && intPtr == _carried && !flag2)
		{
			return false;
		}
		bool result = flag != Carrying || intPtr != _carried;
		Carrying = flag;
		_carried = intPtr;
		CarryName = ((item != null) ? (item.PublicName ?? "") : "");
		_nextDropKey = Frame.UnscaledTime + 1f;
		string text = ((item != null) ? DropKey(item) : "");
		if (text != CarryDropKey)
		{
			CarryDropKey = text;
			result = true;
		}
		return result;
	}

	private string DropKey(Item item)
	{
		Interact_ManualTimedWithCallback interact_ManualTimedWithCallback = item.TryCast<CarryItemEquippableFirstPerson>()?.m_interactDropItem;
		if (interact_ManualTimedWithCallback != null && !interact_ManualTimedWithCallback.WasCollected)
		{
			return UIKitKeys.Binding(interact_ManualTimedWithCallback.m_input);
		}
		Plugin.Error("ui-carry-item-no-drop-key", "The carried object " + item.PublicName + " has no drop interaction of the game's; the weapon list shows no drop key for it.");
		return "";
	}

	private bool Rebuild(bool names, bool keys)
	{
		bool result = false;
		PUI_Inventory pUI_Inventory = GuiManager.PlayerLayer?.Inventory;
		Il2CppStructArray<InventorySlot> il2CppStructArray = pUI_Inventory?.m_slotGUIOrder;
		Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, PUI_InventoryItem> dictionary = pUI_Inventory?.m_inventorySlots;
		int num = 0;
		if (pUI_Inventory != null && !pUI_Inventory.WasCollected && il2CppStructArray != null && dictionary != null)
		{
			if (keys)
			{
				RefreshKeys(ref names);
			}
			PlayerAmmoStorage playerAmmoStorage = ((!(Players.Local != null)) ? null : PlayerBackpackManager.LocalBackpack?.AmmoStorage);
			for (int i = 0; i < il2CppStructArray.Length; i++)
			{
				if (num >= 12)
				{
					break;
				}
				InventorySlot inventorySlot = il2CppStructArray[i];
				if (!dictionary.ContainsKey(inventorySlot))
				{
					continue;
				}
				PUI_InventoryItem pUI_InventoryItem = dictionary[inventorySlot];
				if (pUI_InventoryItem == null || pUI_InventoryItem.WasCollected || pUI_InventoryItem.CurrentState == ePUI_InventortyItemState.Empty)
				{
					continue;
				}
				InventoryRow a = _rows[num];
				bool num2 = names || _items[num] != pUI_InventoryItem.Pointer || a.Slot != inventorySlot;
				string kind = a.Kind;
				string name = a.Name;
				Sprite icon = a.Icon;
				int clipSize = a.ClipSize;
				InventorySlotAmmo inventorySlotAmmo = playerAmmoStorage?.GetInventorySlotAmmo(inventorySlot);
				int num3;
				if (inventorySlotAmmo != null && inventorySlotAmmo.BulletsMaxCap > 0)
				{
					InventorySlotAmmo inventorySlotAmmo2 = inventorySlotAmmo;
					num3 = inventorySlotAmmo2.BulletsMaxCap;
				}
				else
				{
					num3 = -1;
				}
				int reserveMax = num3;
				if (num2)
				{
					kind = pUI_InventoryItem.m_selected_archetypeName?.text ?? "";
					TextMeshPro selected_detailedName = pUI_InventoryItem.m_selected_detailedName;
					name = ((selected_detailedName != null) ? (WeaponListLine.RenamedTo(selected_detailedName) ?? selected_detailedName.text ?? "") : "");
					icon = (ModelPictured(inventorySlot) ? ModelIcon(inventorySlot) : pUI_InventoryItem.m_selected_icon?.sprite);
					int num4;
					if (inventorySlotAmmo != null && inventorySlotAmmo.BulletClipSize > 0)
					{
						InventorySlotAmmo inventorySlotAmmo3 = inventorySlotAmmo;
						num4 = inventorySlotAmmo3.BulletClipSize;
					}
					else
					{
						num4 = -1;
					}
					clipSize = num4;
				}
				InventoryRow b = new InventoryRow(inventorySlot, _keys[(uint)inventorySlot], kind, name, pUI_InventoryItem.CurrentState == ePUI_InventortyItemState.Selected, InventoryAmmo.Shown(pUI_InventoryItem.m_showAmmoClip, pUI_InventoryItem.m_ammoClipAbsVal), InventoryAmmo.Shown(pUI_InventoryItem.m_showAmmoPack, pUI_InventoryItem.m_ammoTotalAbsVal), InventoryAmmo.Shown(pUI_InventoryItem.m_showAmmoTotalRel, pUI_InventoryItem.m_ammoTotalRelVal), pUI_InventoryItem.m_showAmmoInfinite, (inventorySlot == InventorySlot.GearMelee) ? _stamina : (-1f), icon, clipSize, reserveMax);
				if (!Same(in a, in b))
				{
					result = true;
				}
				_rows[num] = b;
				_facts[num] = new SlotFacts(b.Selected, b.Clip, b.ClipSize, b.Infinite);
				_items[num] = pUI_InventoryItem.Pointer;
				num++;
			}
		}
		if (num != _count)
		{
			result = true;
			for (int j = num; j < _count; j++)
			{
				_rows[j] = default(InventoryRow);
				_items[j] = IntPtr.Zero;
			}
		}
		_count = num;
		RefreshHeld();
		return result;
	}

	private static bool ModelPictured(InventorySlot slot)
	{
		if ((uint)((int)slot - 4) <= (uint)InventorySlot.GearSpecial || slot == InventorySlot.Pickup)
		{
			return true;
		}
		return false;
	}

	private Sprite? ModelIcon(InventorySlot slot)
	{
		PlayerBackpack playerBackpack = ((Players.Local != null) ? PlayerBackpackManager.LocalBackpack : null);
		BackpackItem backpackItem;
		Item item = ((playerBackpack != null && playerBackpack.TryGetBackpackItem(slot, out backpackItem) && backpackItem != null && backpackItem.IsLoaded) ? backpackItem.Instance : null);
		Sprite? sprite = ItemModelIcons.Of(item);
		if (sprite == null && (item == null || ItemModelIcons.Waiting(item)))
		{
			_picturePending = true;
		}
		return sprite;
	}

	private void RefreshKeys(ref bool names)
	{
		for (int i = 0; i <= 12; i++)
		{
			InputAction inputAction = ActionOf((InventorySlot)i);
			string text = ((inputAction == InputAction.None) ? "" : UIKitKeys.Binding(inputAction));
			if (!(text == _keys[i]))
			{
				_keys[i] = text;
				names = true;
			}
		}
	}

	private static InputAction ActionOf(InventorySlot slot)
	{
		return slot switch
		{
			InventorySlot.GearMelee => InputAction.SelectMelee,
			InventorySlot.GearStandard => InputAction.SelectStandard,
			InventorySlot.GearSpecial => InputAction.SelectSpecial,
			InventorySlot.GearClass => InputAction.SelectTool,
			InventorySlot.ResourcePack => InputAction.SelectResourcePack,
			InventorySlot.Consumable => InputAction.SelectConsumable,
			InventorySlot.HackingTool => InputAction.SelectHackingTool,
			_ => InputAction.None,
		};
	}

	private static bool Same(in InventoryRow a, in InventoryRow b)
	{
		if (a.Slot == b.Slot && a.Selected == b.Selected && a.Clip == b.Clip && a.Reserve == b.Reserve && a.ReserveRel == b.ReserveRel && a.Infinite == b.Infinite && a.ClipSize == b.ClipSize && a.ReserveMax == b.ReserveMax && a.Icon == b.Icon && string.Equals(a.Key, b.Key, StringComparison.Ordinal) && string.Equals(a.Kind, b.Kind, StringComparison.Ordinal))
		{
			return string.Equals(a.Name, b.Name, StringComparison.Ordinal);
		}
		return false;
	}

	internal void Clear()
	{
		Array.Clear(_rows, 0, 12);
		Array.Clear(_items, 0, 12);
		bool num = _count != 0 || Carrying || Flashlight;
		_count = 0;
		Array.Clear(_facts, 0, 12);
		RefreshHeld();
		Aiming = false;
		Carrying = false;
		CarryName = "";
		CarryDropKey = "";
		_carried = IntPtr.Zero;
		Reloading = false;
		float reloadProgress = (SentryAmmo = -1f);
		ReloadProgress = reloadProgress;
		_sentry = null;
		Flashlight = false;
		_stamina = -1f;
		_nextCarry = (_nextKeys = 0f);
		_numbers = (_names = false);
		if (num)
		{
			Bump();
		}
	}
}
