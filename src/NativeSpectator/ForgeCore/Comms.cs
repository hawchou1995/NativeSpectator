using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;

namespace ForgeCore;

public static class Comms
{
	private static PUI_CommunicationMenu? _menu;

	public static IReadOnlyList<CommsEntry> Entries()
	{
		List<CommsEntry> list = new List<CommsEntry>();
		CommunicationMenuData communicationMenuData = CommunicationMenuData.ProvideInstance();
		if (communicationMenuData == null || communicationMenuData.m_categories == null)
		{
			return list;
		}
		foreach (CommunicationMenuData.Category category in communicationMenuData.m_categories)
		{
			if (category == null || category.Dialogs == null)
			{
				continue;
			}
			foreach (CommunicationMenuData.Dialog dialog in category.Dialogs)
			{
				if (dialog != null)
				{
					list.Add(new CommsEntry(category.Title, dialog.Title, dialog.DialogUID));
				}
			}
		}
		return list;
	}

	public static bool Say(PlayerAgent speaker, uint text, PlayerAgent? target = null)
	{
		if (!(speaker == null) && !speaker.WasCollected)
		{
			IntPtr pointer = speaker.Pointer;
			IntPtr? obj = Players.Local?.Pointer;
			if (!(pointer != obj))
			{
				uint num = 0u;
				foreach (CommsEntry item in Entries())
				{
					if (item.Text == text)
					{
						num = item.Dialog;
						break;
					}
				}
				if (num == 0 || !PlayerDialogManager.IsDialogValid(num))
				{
					return false;
				}
				PlayerDialogManager.WantToStartDialogForced(num, speaker);
				if (_menu == null || _menu.WasCollected)
				{
					Il2CppReferenceArray<UnityEngine.Object> il2CppReferenceArray = Resources.FindObjectsOfTypeAll(Il2CppType.Of<PUI_CommunicationMenu>());
					_menu = ((il2CppReferenceArray != null && il2CppReferenceArray.Length > 0) ? il2CppReferenceArray[0].TryCast<PUI_CommunicationMenu>() : null);
				}
				CommunicationMenu communicationMenu = ((_menu == null) ? null : _menu.m_menu);
				if (communicationMenu == null)
				{
					return false;
				}
				communicationMenu.BroadcastDialog(speaker, text, target);
				return true;
			}
		}
		return false;
	}
}
