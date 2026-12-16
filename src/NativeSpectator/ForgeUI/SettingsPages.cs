using System;
using System.Collections.Generic;
using CellMenu;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public static class SettingsPages
{
	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_PageSettings), "CreateKeyMappingSubMenu")]
	private static class KeyPageBuild
	{
		[HarmonyPrefix]
		private static void Prefix(eSettingsSubMenuId subMenuId)
		{
			_keyMapping = subMenuId;
		}

		[HarmonyPostfix]
		private static void Postfix()
		{
			_keyMapping = null;
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_PageSettings), "CreateSubmenu")]
	private static class SubmenuBuild
	{
		[HarmonyPrefix]
		private static void Prefix(CM_PageSettings __instance, eSettingsSubMenuId subMenuId, Il2CppSystem.Collections.Generic.List<iSettingsFieldData> settingsData)
		{
			_submenu = (subMenuId, __instance, settingsData?.Pointer ?? IntPtr.Zero);
		}

		[HarmonyPostfix]
		private static void Postfix()
		{
			_submenu = null;
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_ScrollWindow), "SetContentItems")]
	private static class PageLayout
	{
		[HarmonyPrefix]
		private static void Prefix(CM_ScrollWindow __instance, Il2CppSystem.Collections.Generic.List<iScrollWindowContent> contentItems, out bool __state)
		{
			__state = false;
			if (contentItems == null)
			{
				return;
			}
			eSettingsSubMenuId? keyMapping = _keyMapping;
			if (keyMapping.HasValue)
			{
				eSettingsSubMenuId valueOrDefault = keyMapping.GetValueOrDefault();
				_laying = (Builder: PageBuilder.KeyMapping, Page: valueOrDefault, Settings: null, List: IntPtr.Zero);
			}
			else
			{
				(eSettingsSubMenuId, CM_PageSettings, IntPtr)? submenu = _submenu;
				if (!submenu.HasValue)
				{
					return;
				}
				(eSettingsSubMenuId, CM_PageSettings, IntPtr) valueOrDefault2 = submenu.GetValueOrDefault();
				_laying = (Builder: PageBuilder.Submenu, Page: valueOrDefault2.Item1, Settings: valueOrDefault2.Item2, List: valueOrDefault2.Item3);
			}
			_keyMapping = null;
			_submenu = null;
			__state = true;
			(PageBuilder, eSettingsSubMenuId, CM_PageSettings, IntPtr) laying = _laying;
			Built.Add((laying.Item1, laying.Item2));
			if (laying.Item1 == PageBuilder.Submenu && Groups.Count > 0)
			{
				OptionRows.Seen(contentItems);
			}
			foreach (PageRows group in Groups)
			{
				if (Lays(group, laying))
				{
					group.Items.Clear();
					try
					{
						group.Append(__instance, contentItems);
					}
					catch (Exception ex)
					{
						Plugin.Error("ui-adding-games-settings-page-failed", "Adding " + group.Owner + " to the game's " + group.Page.ToString() + " settings page failed: " + ex);
					}
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(CM_ScrollWindow __instance, bool __state)
		{
			if (!__state)
			{
				return;
			}
			(PageBuilder, eSettingsSubMenuId, CM_PageSettings, IntPtr) laying = _laying;
			foreach (PageRows group in Groups)
			{
				if (Lays(group, laying) && group.Items.Count != 0)
				{
					try
					{
						CheckLaidOut(group, __instance);
					}
					catch (Exception ex)
					{
						Plugin.Error("ui-checking-games-settings-page-failed", "Checking " + group.Owner + " on the game's " + group.Page.ToString() + " settings page failed: " + ex);
					}
				}
			}
		}

		private static bool Lays(PageRows group, (PageBuilder Builder, eSettingsSubMenuId Page, CM_PageSettings? Settings, IntPtr List) built)
		{
			if (group.Builder == built.Builder && group.Page == built.Page)
			{
				return group.Takes(built.Settings, built.List);
			}
			return false;
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_SettingsItem), "UpdateText")]
	private static class RowSkip
	{
		[HarmonyPrefix]
		private static bool Prefix(CM_SettingsItem __instance)
		{
			return !Copies.Contains(__instance.Pointer);
		}
	}

	[PatchGroup(PatchGroup.Settings)]
	[HarmonyPatch(typeof(CM_PageSettings), "ResetPageSettings")]
	private static class PageReset
	{
		[HarmonyPostfix]
		private static void Postfix(eSettingsSubMenuId settingsMenuId)
		{
			foreach (PageRows group in Groups)
			{
				if (group.Page == settingsMenuId)
				{
					try
					{
						group.PageReset();
					}
					catch (Exception ex)
					{
						Plugin.Error("ui-resetting-failed", "Resetting " + group.Owner + " failed: " + ex);
					}
				}
			}
		}
	}

	private static readonly System.Collections.Generic.List<PageRows> Groups = new System.Collections.Generic.List<PageRows> { KeyBindSettings.Group };

	private static readonly System.Collections.Generic.HashSet<(PageBuilder, eSettingsSubMenuId)> Built = new System.Collections.Generic.HashSet<(PageBuilder, eSettingsSubMenuId)>();

	private static eSettingsSubMenuId? _keyMapping;

	private static (eSettingsSubMenuId Page, CM_PageSettings Settings, IntPtr List)? _submenu;

	private static (PageBuilder Builder, eSettingsSubMenuId Page, CM_PageSettings? Settings, IntPtr List) _laying;

	internal static readonly System.Collections.Generic.HashSet<IntPtr> Copies = new System.Collections.Generic.HashSet<IntPtr>();

	internal static bool AddRows(UIKitMod mod, string id, SettingsBlock block, System.Collections.Generic.IReadOnlyList<SettingsRow> rows, Action? onReset)
	{
		if (!Enum.IsDefined(typeof(SettingsBlock), block))
		{
			throw new ArgumentOutOfRangeException("block");
		}
		if (rows == null || rows.Count == 0)
		{
			throw new ArgumentException("Give at least one row.", "rows");
		}
		foreach (SettingsRow row in rows)
		{
			if (row == null)
			{
				throw new ArgumentException("A row is null.", "rows");
			}
		}
		foreach (PageRows group in Groups)
		{
			if (group is OptionRows optionRows && optionRows.Id == id)
			{
				Plugin.Error("ui-settings-rows-name-taken", "The settings rows " + id + " are already added; these are not.");
				return false;
			}
		}
		if (Built.Contains((PageBuilder.Submenu, OptionRows.PageOf(block))))
		{
			Plugin.Error("ui-settings-rows-were-added-after-game-built", "The settings rows " + id + " were added after the game built its settings and are not listed there; add them in the package's Load.");
			return false;
		}
		PatchGroups.Ensure(PatchGroup.Settings);
		Groups.Add(new OptionRows(mod, id, block, rows, onReset));
		return true;
	}

	internal static string Readback(string id)
	{
		foreach (PageRows group in Groups)
		{
			if (group is OptionRows optionRows && optionRows.Id == id)
			{
				return optionRows.Readback();
			}
		}
		return "no settings rows " + id;
	}

	public static bool AddAudioSliders(string sectionId, string headingKey, System.Collections.Generic.IReadOnlyList<SettingsSlider> sliders, Action? onPageReset = null)
	{
		if (string.IsNullOrWhiteSpace(sectionId))
		{
			throw new ArgumentException("Name the section.", "sectionId");
		}
		if (sliders == null || sliders.Count == 0)
		{
			throw new ArgumentException("Give at least one slider.", "sliders");
		}
		foreach (PageRows group in Groups)
		{
			if (group is SliderRows sliderRows && sliderRows.Id == sectionId)
			{
				return false;
			}
		}
		if (Built.Contains((PageBuilder.Submenu, eSettingsSubMenuId.Audio)))
		{
			Plugin.Error("ui-sliders-were-added-after-game-built", "The sliders of " + sectionId + " were added after the game built its audio settings page and are not listed there; add them in the package's Load.");
			return false;
		}
		PatchGroups.Ensure(PatchGroup.Settings);
		Groups.Add(new SliderRows(sectionId, eSettingsSubMenuId.Audio, eCellSettingID.Audio_SFXVolume, headingKey, sliders, onPageReset));
		return true;
	}

	internal static void Update()
	{
		foreach (PageRows group in Groups)
		{
			group.Update();
		}
	}

	internal static void CopyRows(PageRows owner, CM_SettingsItem template, string holderName, Il2CppSystem.Collections.Generic.List<iScrollWindowContent> content, Func<Transform, System.Collections.Generic.IEnumerable<CM_SettingsItem>> copy)
	{
		Transform parent = template.transform.parent;
		GameObject gameObject = new GameObject(holderName);
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		try
		{
			owner.Items.AddRange(copy(gameObject.transform));
			foreach (CM_SettingsItem item in owner.Items)
			{
				item.transform.SetParent(parent, worldPositionStays: false);
				content.Add(new iScrollWindowContent(item.Pointer));
			}
		}
		finally
		{
			UnityEngine.Object.Destroy(gameObject);
		}
	}

	internal static void Drop(CM_ScrollWindow? window, System.Collections.Generic.List<CM_SettingsItem> rows)
	{
		System.Collections.Generic.HashSet<IntPtr> hashSet = new System.Collections.Generic.HashSet<IntPtr>();
		foreach (CM_SettingsItem row in rows)
		{
			if (!row.WasCollected)
			{
				hashSet.Add(row.Pointer);
			}
		}
		if (hashSet.Count == 0)
		{
			return;
		}
		if (window != null && !window.WasCollected)
		{
			Il2CppSystem.Collections.Generic.List<iScrollWindowContent> contentItems = window.m_contentItems;
			if (contentItems != null)
			{
				Il2CppSystem.Collections.Generic.List<iScrollWindowContent> list = new Il2CppSystem.Collections.Generic.List<iScrollWindowContent>();
				for (int i = 0; i < contentItems.Count; i++)
				{
					if (contentItems[i] != null && !hashSet.Contains(contentItems[i].Pointer))
					{
						list.Add(contentItems[i]);
					}
				}
				if (list.Count != contentItems.Count)
				{
					window.m_contentItems = list;
				}
			}
		}
		foreach (CM_SettingsItem row2 in rows)
		{
			if (!row2.WasCollected)
			{
				Copies.Remove(row2.Pointer);
				UnityEngine.Object.Destroy(row2.gameObject);
			}
		}
	}

	private static void CheckLaidOut(PageRows group, CM_ScrollWindow window)
	{
		Il2CppSystem.Collections.Generic.List<iScrollWindowContent> contentItems = window.m_contentItems;
		Transform transform = ((window.m_contentContainer == null) ? null : window.m_contentContainer.transform);
		int num = 0;
		if (contentItems != null)
		{
			for (int i = 0; i < contentItems.Count; i++)
			{
				Component component = contentItems[i]?.TryCast<Component>();
				if ((object)component == null || component == null)
				{
					Plugin.Error("ui-games-settings-page-holds-empty", "The game's " + group.Page.ToString() + " settings page holds an empty or destroyed row at " + i + " after laying out " + group.Owner + ".");
					continue;
				}
				foreach (CM_SettingsItem item in group.Items)
				{
					if (!item.WasCollected && item.Pointer == component.Pointer)
					{
						num++;
						break;
					}
				}
			}
		}
		int num2 = 0;
		foreach (CM_SettingsItem item2 in group.Items)
		{
			if (item2.WasCollected || transform == null || item2.transform.parent != transform)
			{
				num2++;
			}
		}
		if (num != group.Items.Count || num2 > 0)
		{
			Plugin.Error("ui-games-settings-page-laid-out-rows", "The game's " + group.Page.ToString() + " settings page laid out " + num + " of " + group.Items.Count + " rows of " + group.Owner + " (" + num2 + " outside its content).");
		}
	}
}
