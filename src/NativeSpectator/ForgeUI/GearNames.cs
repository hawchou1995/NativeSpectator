using System;
using System.Collections.Generic;
using System.Reflection;
using CellMenu;
using ForgeCore;
using Gear;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppSystem.Collections.Generic;
using Player;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class GearNames
{
	[PatchGroup(PatchGroup.GearNames)]
	[HarmonyPatch]
	private static class LobbySlotText
	{
		private static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(CM_InventorySlotItem), "LoadData");
			yield return AccessTools.Method(typeof(CM_InventorySlotItem), "UpdateText");
		}

		[HarmonyPostfix]
		private static void Postfix(CM_InventorySlotItem __instance)
		{
			if (Book.IsEmpty)
			{
				return;
			}
			try
			{
				Retext(__instance);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-gear-name-gear-slot", "A gear name in a gear slot could not be translated: " + ex);
			}
		}
	}

	[PatchGroup(PatchGroup.GearNames)]
	[HarmonyPatch(typeof(CM_PlayerLobbyBar), "UpdateWeaponWindowInfo")]
	private static class LobbyWeaponWindow
	{
		[HarmonyPostfix]
		private static void Postfix(CM_PlayerLobbyBar __instance)
		{
			if (Book.IsEmpty)
			{
				return;
			}
			try
			{
				RetextChildren(__instance);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-gear-name-lobby-weapon-window", "A gear name in the lobby weapon window could not be translated: " + ex);
			}
		}
	}

	private static readonly GearNameBook Book = new GearNameBook();

	private static readonly InventorySlot[] GearSlots = new InventorySlot[4]
	{
		InventorySlot.GearStandard,
		InventorySlot.GearSpecial,
		InventorySlot.GearMelee,
		InventorySlot.GearClass
	};

	private static readonly InventorySlot[] AllSlots = Enum.GetValues<InventorySlot>();

	private static readonly IntPtr[] SlotItem = new IntPtr[4];

	private static readonly IntPtr[] SlotRange = new IntPtr[4];

	private static readonly GearNameRule?[] SlotRule = new GearNameRule[4];

	internal static void Register(UITexts texts, string find, string key, bool byPacket)
	{
		if (texts == null)
		{
			throw new ArgumentNullException("texts");
		}
		PatchGroups.Ensure(PatchGroup.GearNames);
		string text = Book.Add(texts, find, texts, key, byPacket);
		if (text != null)
		{
			Plugin.Error("ui-gear-name-not-added", "Gear name not added: " + text + ".");
		}
	}

	internal static void Register(string packetName, Func<string> name)
	{
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		PatchGroups.Ensure(PatchGroup.GearNames);
		string text = Book.Add(name.Method.Module.Assembly, packetName, name, byPacket: true);
		if (text != null)
		{
			Plugin.Error("ui-gear-name-not-added", "Gear name not added: " + text + ".");
		}
	}

	internal static void LanguageChanged()
	{
		if (Book.IsEmpty)
		{
			return;
		}
		foreach (UnityEngine.Object item in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<CM_InventorySlotItem>()))
		{
			Retext(item.Cast<CM_InventorySlotItem>());
		}
		foreach (UnityEngine.Object item2 in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<CM_PlayerLobbyBar>()))
		{
			RetextChildren(item2.Cast<CM_PlayerLobbyBar>());
		}
		foreach (UnityEngine.Object item3 in UnityEngine.Object.FindObjectsOfType(Il2CppType.Of<PUI_InventoryItem>()))
		{
			RetextChildren(item3.Cast<PUI_InventoryItem>());
		}
		NameSlots();
	}

	private static void Retext(TextMeshPro? text)
	{
		if (!(text == null) && !text.WasCollected)
		{
			string text2 = text.text;
			string text3 = Book.Display(text2);
			if ((object)text3 != text2)
			{
				text.text = text3;
			}
		}
	}

	private static void Retext(CM_InventorySlotItem item)
	{
		if (!(item == null) && !item.WasCollected)
		{
			string gearPublicName = item.GearPublicName;
			string text = Book.Display(gearPublicName);
			if ((object)text != gearPublicName)
			{
				item.GearPublicName = text;
			}
			string gearArchetypeName = item.GearArchetypeName;
			text = Book.Display(gearArchetypeName);
			if ((object)text != gearArchetypeName)
			{
				item.GearArchetypeName = text;
			}
			string gearDescription = item.GearDescription;
			text = Book.Display(gearDescription);
			if ((object)text != gearDescription)
			{
				item.GearDescription = text;
			}
			Retext(item.m_nameText);
			Retext(item.m_subTitleText);
			Retext(item.m_descText);
		}
	}

	private static void RetextChildren(Component? root)
	{
		if (root == null || root.WasCollected)
		{
			return;
		}
		foreach (TextMeshPro componentsInChild in root.GetComponentsInChildren<TextMeshPro>(includeInactive: true))
		{
			Retext(componentsInChild);
		}
	}

	private static void NameSlots()
	{
		if (!Book.HasPackets)
		{
			return;
		}
		Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, PUI_InventoryItem> dictionary = GuiManager.PlayerLayer?.Inventory?.m_inventorySlots;
		if (dictionary == null || Players.Local == null)
		{
			return;
		}
		PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
		if (localBackpack == null)
		{
			return;
		}
		for (int i = 0; i < GearSlots.Length; i++)
		{
			InventorySlot inventorySlot = GearSlots[i];
			if (!dictionary.ContainsKey(inventorySlot))
			{
				continue;
			}
			PUI_InventoryItem pUI_InventoryItem = dictionary[inventorySlot];
			if (!(pUI_InventoryItem == null) && !pUI_InventoryItem.WasCollected)
			{
				GearNameRule gearNameRule = RuleOf(i, localBackpack, inventorySlot);
				if (gearNameRule != null)
				{
					Draw(pUI_InventoryItem.m_slim_archetypeName, gearNameRule.Shown);
					Draw(pUI_InventoryItem.m_selected_archetypeName, gearNameRule.Shown);
					Draw(pUI_InventoryItem.m_selected_detailedName, gearNameRule.Shown);
				}
			}
		}
	}

	private static GearNameRule? RuleOf(int index, PlayerBackpack backpack, InventorySlot slot)
	{
		if (!backpack.TryGetBackpackItem(slot, out var backpackItem) || backpackItem == null)
		{
			SlotItem[index] = (SlotRange[index] = IntPtr.Zero);
			return SlotRule[index] = null;
		}
		GearIDRange gearIDRange = backpackItem.GearIDRange;
		IntPtr intPtr = gearIDRange?.Pointer ?? IntPtr.Zero;
		if (backpackItem.Pointer != SlotItem[index] || intPtr != SlotRange[index])
		{
			SlotItem[index] = backpackItem.Pointer;
			SlotRange[index] = intPtr;
			SlotRule[index] = Book.ForPacket(gearIDRange?.PublicGearName);
		}
		else
		{
			Book.Sync();
		}
		return SlotRule[index];
	}

	private static void Draw(TextMeshPro? line, string name)
	{
		if (line != null && !line.WasCollected && line.text != name)
		{
			line.text = name;
		}
	}

	internal static void ListRowsNamed(PUI_Inventory list)
	{
		if (Book.IsEmpty)
		{
			return;
		}
		try
		{
			Il2CppSystem.Collections.Generic.Dictionary<InventorySlot, PUI_InventoryItem> inventorySlots = list.m_inventorySlots;
			if (inventorySlots == null)
			{
				return;
			}
			InventorySlot[] allSlots = AllSlots;
			foreach (InventorySlot key in allSlots)
			{
				if (inventorySlots.ContainsKey(key))
				{
					PUI_InventoryItem pUI_InventoryItem = inventorySlots[key];
					if (!(pUI_InventoryItem == null) && !pUI_InventoryItem.WasCollected)
					{
						Retext(pUI_InventoryItem.m_slim_archetypeName);
						Retext(pUI_InventoryItem.m_selected_archetypeName);
						Retext(pUI_InventoryItem.m_selected_detailedName);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-gear-name-weapon-list", "A gear name in the weapon list could not be translated: " + ex);
		}
	}

	internal static void ListSlotNamed()
	{
		try
		{
			NameSlots();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-gear-names-gear-name-weapon-list", "A gear name in the weapon list could not be set: " + ex);
		}
	}
}
