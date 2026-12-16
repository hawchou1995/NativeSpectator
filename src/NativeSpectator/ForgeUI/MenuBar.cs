using System;
using System.Collections.Generic;
using CellMenu;
using ForgeCore;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

internal static class MenuBar
{
	private sealed class Bar
	{
		internal CM_MenuBar Native;

		internal int Version = -1;

		internal int Width;

		internal int Height;

		internal readonly System.Collections.Generic.Dictionary<string, Entry> Entries = new System.Collections.Generic.Dictionary<string, Entry>();
	}

	private sealed class Entry
	{
		internal MenuBarButton Registration;

		internal CM_MenuBarItem Item;

		internal RouteKey Route;

		internal MenuBarPage? Page;

		internal int ClosedFrame = -1;

		internal MenuItemTooltip? Tip;

		internal bool TipTried;
	}

	[PatchGroup(PatchGroup.MenuBar)]
	[HarmonyPatch(typeof(CM_MenuBar), "Setup")]
	private static class BarSetup
	{
		[HarmonyPostfix]
		private static void Postfix(CM_MenuBar __instance)
		{
			try
			{
				Bar bar = Track(__instance);
				if (Registered.Ordered.Count > 0)
				{
					Sync(bar);
				}
				else
				{
					bar.Version = _version;
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-adding-menu-bar-buttons-failed", "Adding menu bar buttons failed: " + ex);
			}
		}
	}

	[PatchGroup(PatchGroup.MenuBar)]
	[HarmonyPatch(typeof(CM_MenuBar), "UpdateMenuOptions")]
	private static class BarLayout
	{
		[HarmonyPostfix]
		private static void Postfix(CM_MenuBar __instance)
		{
			if (Registered.Ordered.Count == 0)
			{
				return;
			}
			try
			{
				Bar bar = Track(__instance);
				if (bar.Version != _version)
				{
					Sync(bar);
				}
				else
				{
					Layout(bar);
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-placing-menu-bar-buttons-failed", "Placing menu bar buttons failed: " + ex);
			}
		}
	}

	[PatchGroup(PatchGroup.MenuBar)]
	[HarmonyPatch(typeof(CM_PopupOverlay), "OnBtnPressAnywhere")]
	private static class BarPopups
	{
		[HarmonyPostfix]
		private static void Postfix(CM_PopupOverlay __instance, Il2CppSystem.Collections.Generic.List<iCellMenuCursorItem> hoverItems)
		{
			CM_MenuBar cM_MenuBar = __instance.m_controller?.TryCast<CM_MenuBar>();
			if (cM_MenuBar == null || _opening || !PressedOutside(__instance, hoverItems))
			{
				return;
			}
			try
			{
				MenuBar.PopupsHidden?.Invoke(cM_MenuBar);
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-window-menu-bar-failed-close", "A window on the menu bar failed to close: " + ex);
			}
			if (!Bars.TryGetValue(cM_MenuBar.Pointer, out Bar value))
			{
				return;
			}
			try
			{
				CloseAll(value);
			}
			catch (Exception ex2)
			{
				Plugin.Error("ui-closing-menu-bar-pages-failed", "Closing menu bar pages failed: " + ex2);
			}
		}

		private static bool PressedOutside(CM_PopupOverlay popup, Il2CppSystem.Collections.Generic.List<iCellMenuCursorItem> hover)
		{
			if (!popup.m_enabled || hover == null)
			{
				return false;
			}
			Il2CppReferenceArray<iCellMenuCursorItem> childItems = popup.m_childItems;
			for (int i = 0; i < hover.Count; i++)
			{
				int iD = hover[i].ID;
				if (iD == popup.ID)
				{
					return false;
				}
				if (childItems == null)
				{
					continue;
				}
				foreach (iCellMenuCursorItem item in childItems)
				{
					if (item.ID == iD)
					{
						return false;
					}
				}
			}
			return true;
		}
	}

	internal static readonly Vector2 PageSize = new Vector2(1400f, 720f);

	private const float PageY = -90f;

	private const float ContentPadding = 24f;

	private const float MaxButtonWidth = 560f;

	private static readonly Registry<MenuBarButton> Registered = new Registry<MenuBarButton>();

	private static readonly System.Collections.Generic.Dictionary<IntPtr, Bar> Bars = new System.Collections.Generic.Dictionary<IntPtr, Bar>();

	private static readonly System.Collections.Generic.List<IntPtr> Gone = new System.Collections.Generic.List<IntPtr>();

	private static int _version;

	private static bool _opening;

	internal static event Action<CM_MenuBar>? PopupsHidden;

	internal static MenuBarButton? Add(MenuBarButton button)
	{
		string text = Registered.Add(button.Id, button);
		if (text != null)
		{
			Plugin.Error("ui-menu-bar-button-not-added", "Menu bar button not added: " + text + ".");
			return null;
		}
		_version++;
		if (!PatchGroups.Has(PatchGroup.MenuBar))
		{
			PatchGroups.Ensure(PatchGroup.MenuBar);
			foreach (CM_MenuBar item in UnityEngine.Object.FindObjectsOfType<CM_MenuBar>())
			{
				Track(item);
			}
		}
		if (button.BuildScreen != null)
		{
			PatchGroups.Ensure(PatchGroup.MenuScreen);
		}
		return button;
	}

	internal static void Remove(MenuBarButton button)
	{
		if (Registered.Remove(button.Id, button))
		{
			_version++;
		}
	}

	internal static void Changed()
	{
		_version++;
	}

	internal static void LanguageChanged()
	{
		_version++;
		MenuScreens.Rebuild();
		foreach (Bar value in Bars.Values)
		{
			if (value.Native == null || value.Native.WasCollected)
			{
				continue;
			}
			foreach (Entry value2 in value.Entries.Values)
			{
				if (value2.Page == null)
				{
					continue;
				}
				bool isOpen = value2.Page.IsOpen;
				value2.Page.Destroy();
				value2.Page = null;
				if (isOpen)
				{
					try
					{
						Open(value, value2.Registration, value2);
					}
					catch (Exception ex)
					{
						Plugin.Error("ui-menu-bar-page", "Menu bar page '" + value2.Registration.Id + "' could not be reopened in the new language: " + ex);
					}
				}
			}
		}
	}

	internal static void Update()
	{
		MenuScreens.Update();
		if (Bars.Count == 0)
		{
			return;
		}
		Gone.Clear();
		foreach (var (item, bar2) in Bars)
		{
			if (bar2.Native == null || bar2.Native.WasCollected)
			{
				Gone.Add(item);
				continue;
			}
			try
			{
				if (!bar2.Native.gameObject.activeInHierarchy || (bar2.Native.m_basePage != null && !bar2.Native.m_basePage.gameObject.activeInHierarchy))
				{
					CloseAll(bar2);
				}
				if (bar2.Version != _version)
				{
					Sync(bar2);
				}
				else if (bar2.Width != Frame.ScreenWidth || bar2.Height != Frame.ScreenHeight)
				{
					Layout(bar2);
				}
				foreach (Entry value in bar2.Entries.Values)
				{
					MenuBarPage? page = value.Page;
					if (page != null && page.IsOpen)
					{
						CenterWindow(bar2.Native, value.Page.Window);
					}
					Tooltip(value);
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-menu-bar-buttons-failed-update", "Menu bar buttons failed to update: " + ex);
			}
		}
		foreach (IntPtr item2 in Gone)
		{
			foreach (Entry value2 in Bars[item2].Entries.Values)
			{
				Destroy(value2);
			}
			Bars.Remove(item2);
		}
	}

	internal static CM_MenuBar? ActiveBar()
	{
		foreach (Bar value in Bars.Values)
		{
			if (value.Native != null && !value.Native.WasCollected && value.Native.gameObject.activeInHierarchy && (value.Native.m_basePage == null || value.Native.m_basePage.gameObject.activeInHierarchy))
			{
				return value.Native;
			}
		}
		return null;
	}

	private static Bar Track(CM_MenuBar native)
	{
		if (!Bars.TryGetValue(native.Pointer, out Bar value))
		{
			System.Collections.Generic.Dictionary<IntPtr, Bar> bars = Bars;
			IntPtr pointer = native.Pointer;
			Bar obj = new Bar
			{
				Native = native
			};
			value = obj;
			bars[pointer] = obj;
		}
		return value;
	}

	private static void Sync(Bar bar)
	{
		int version = _version;
		System.Collections.Generic.HashSet<string> hashSet = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
		System.Collections.Generic.IReadOnlyList<MenuBarButton> ordered = Registered.Ordered;
		for (int i = 0; i < ordered.Count; i++)
		{
			MenuBarButton menuBarButton = ordered[i];
			hashSet.Add(menuBarButton.Id);
			if (!bar.Entries.TryGetValue(menuBarButton.Id, out Entry value) || value.Registration != menuBarButton || value.Item == null || value.Item.WasCollected)
			{
				if (value != null)
				{
					Destroy(value);
					bar.Entries.Remove(menuBarButton.Id);
				}
				value = (bar.Entries[menuBarButton.Id] = Create(bar, menuBarButton));
			}
			string shownTitle = menuBarButton.ShownTitle;
			value.Item.SetText(RichText.Plain(shownTitle));
			value.Item.CorrectSizeToText(0f, 560f);
			value.Page?.SetTitle(shownTitle);
		}
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		foreach (var (item, entry3) in bar.Entries)
		{
			if (!hashSet.Contains(item))
			{
				list.Add(item);
				Destroy(entry3);
			}
		}
		foreach (string item2 in list)
		{
			bar.Entries.Remove(item2);
		}
		Layout(bar);
		bar.Version = version;
	}

	private static void Tooltip(Entry entry)
	{
		CM_MenuBarItem item = entry.Item;
		if (item == null || item.WasCollected)
		{
			return;
		}
		int num;
		if (item.m_isHovering)
		{
			MenuBarPage? page = entry.Page;
			num = ((page == null || !page.IsOpen) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool flag = (byte)num != 0;
		if (entry.Tip == null)
		{
			if (!flag || entry.TipTried || entry.Registration.Tooltip == null)
			{
				return;
			}
			entry.TipTried = true;
			entry.Tip = MenuItemTooltip.On(item, (Rect box) => new Rect(box.CenterX() - box.Width() * 4f, box.YMin() - box.Height() * 6f, box.Width() * 8f, box.Height() * 7f));
			if (entry.Tip == null)
			{
				return;
			}
		}
		entry.Tip.Show(flag ? entry.Registration.ShownTooltip : null, flag);
	}

	private static void Destroy(Entry entry)
	{
		entry.Tip?.Destroy();
		Input.Unroute(entry.Route);
		entry.Page?.Destroy();
		if (entry.Item != null && !entry.Item.WasCollected)
		{
			UnityEngine.Object.Destroy(entry.Item.gameObject);
		}
	}

	private static Entry Create(Bar bar, MenuBarButton button)
	{
		Bar bar2 = bar;
		MenuBarButton button2 = button;
		CM_MenuBar native = bar2.Native;
		GameObject gameObject = UnityEngine.Object.Instantiate(native.m_menuBarItemPrefab ?? throw new InvalidOperationException("the menu bar has no item prefab"), native.transform);
		try
		{
			gameObject.name = "ForgeUI.MenuBar." + button2.Id;
			NativeUi.StripLocalization(gameObject);
			CM_MenuBarItem cM_MenuBarItem = gameObject.GetComponent<CM_MenuBarItem>() ?? throw new InvalidOperationException("the menu bar item prefab has no CM_MenuBarItem");
			cM_MenuBarItem.SetAnchor(GuiAnchor.TopLeft);
			cM_MenuBarItem.Setup(native.m_root, eCM_MenuPage.CMP_NONE);
			cM_MenuBarItem.m_alphaTextOnHover = true;
			cM_MenuBarItem.CheckAndSetTextAlpha();
			Entry entry = new Entry
			{
				Registration = button2,
				Item = cM_MenuBarItem
			};
			entry.Route = Input.Route(cM_MenuBarItem, delegate
			{
				Click(bar2, button2, entry);
			}, null);
			return entry;
		}
		catch
		{
			gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(gameObject);
			throw;
		}
	}

	private static void Layout(Bar bar)
	{
		CM_MenuBar native = bar.Native;
		int screenWidth = Frame.ScreenWidth;
		int screenHeight = Frame.ScreenHeight;
		float buttonLeftSpacing = native.m_buttonLeftSpacing;
		float num = 0f;
		CM_MenuBarItem[] array = new CM_MenuBarItem[3] { native.m_settings, native.m_rundown, native.m_loadout };
		foreach (CM_MenuBarItem cM_MenuBarItem in array)
		{
			if (cM_MenuBarItem != null && cM_MenuBarItem.gameObject.activeSelf)
			{
				num = Math.Max(num, cM_MenuBarItem.transform.localPosition.x + Math.Max(cM_MenuBarItem.GetSize().x, buttonLeftSpacing));
			}
		}
		float num2 = float.PositiveInfinity;
		array = new CM_MenuBarItem[3] { native.m_exitLobbyAndExpedition, native.m_returnToLobby, native.m_quitGame };
		foreach (CM_MenuBarItem cM_MenuBarItem2 in array)
		{
			if (cM_MenuBarItem2 != null && cM_MenuBarItem2.gameObject.activeSelf)
			{
				num2 = Math.Min(num2, LeftEdge(native.transform, cM_MenuBarItem2.gameObject));
			}
		}
		if (native.m_expIcon != null && native.m_expIcon.gameObject.activeSelf)
		{
			num2 = Math.Min(num2, LeftEdge(native.transform, native.m_expIcon.gameObject));
		}
		if (native.m_expText != null && native.m_expText.gameObject.activeInHierarchy)
		{
			num2 = Math.Min(num2, LeftEdge(native.transform, native.m_expText.gameObject));
		}
		if (native.m_statusAlign != null && native.m_statusAlign.gameObject.activeInHierarchy)
		{
			num2 = Math.Min(num2, LeftEdge(native.transform, native.m_statusAlign.gameObject));
		}
		System.Collections.Generic.List<Entry> list = new System.Collections.Generic.List<Entry>();
		System.Collections.Generic.IReadOnlyList<MenuBarButton> ordered = Registered.Ordered;
		for (int j = 0; j < ordered.Count; j++)
		{
			if (bar.Entries.TryGetValue(ordered[j].Id, out Entry value) && value.Item != null && !value.Item.WasCollected)
			{
				list.Add(value);
			}
		}
		System.Collections.Generic.List<float> list2 = new System.Collections.Generic.List<float>();
		foreach (Entry item2 in list)
		{
			list2.Add(item2.Item.GetSize().x);
		}
		float?[] array2 = MenuBarLayout.Place(num, buttonLeftSpacing, list2, num2);
		for (int k = 0; k < list.Count; k++)
		{
			Entry entry = list[k];
			CM_MenuBarItem item = entry.Item;
			float? num3 = array2[k];
			if (!num3.HasValue)
			{
				Plugin.Error("ui-menu-bar-button-does-not-fit", "Menu bar button '" + item.gameObject.name + "' does not fit before the game's status and right-hand buttons and is not shown.");
				entry.Page?.Close();
				item.SetVisible(visible: false);
			}
			else
			{
				item.SetVisible(visible: true);
				item.SetXOffset(num3.Value);
			}
		}
		bar.Width = screenWidth;
		bar.Height = screenHeight;
	}

	private static float LeftEdge(Transform bar, GameObject go)
	{
		float num = float.PositiveInfinity;
		foreach (Renderer componentsInChild in go.GetComponentsInChildren<Renderer>(includeInactive: false))
		{
			if (componentsInChild.enabled)
			{
				num = Math.Min(num, bar.InverseTransformPoint(componentsInChild.bounds.min).x);
			}
		}
		foreach (Collider2D componentsInChild2 in go.GetComponentsInChildren<Collider2D>(includeInactive: false))
		{
			if (componentsInChild2.enabled)
			{
				num = Math.Min(num, bar.InverseTransformPoint(componentsInChild2.bounds.min).x);
			}
		}
		return num;
	}

	private static void Click(Bar bar, MenuBarButton button, Entry entry)
	{
		if (button.BuildScreen != null)
		{
			Notify(button.Id, button.OnClick);
			if (!MenuScreens.Open(button))
			{
				Plugin.Error("ui-menu-bar-screen", "Menu bar screen '" + button.Id + "' could not be opened: the main menu has no settings page.");
			}
			return;
		}
		if (button.Build == null)
		{
			try
			{
				button.OnClick();
				return;
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-menu-bar-button-click-failed", "Menu bar button '" + button.Id + "' click failed: " + ex);
				return;
			}
		}
		Notify(button.Id, button.OnClick);
		if (entry.Page != null && entry.Page.IsOpen)
		{
			entry.Page.Close();
		}
		else if (entry.ClosedFrame != Time.frameCount)
		{
			try
			{
				Open(bar, button, entry);
			}
			catch (Exception ex2)
			{
				Plugin.Error("ui-menu-bar-menu-bar-page", "Menu bar page '" + button.Id + "' could not be opened: " + ex2);
			}
		}
	}

	private static void Open(Bar bar, MenuBarButton button, Entry entry)
	{
		Entry entry2 = entry;
		CM_MenuBar native = bar.Native;
		_opening = true;
		try
		{
			native.SetPopupVisible(visible: false);
		}
		finally
		{
			_opening = false;
		}
		CloseAll(bar);
		if (entry2.Page == null)
		{
			Transform root;
			Vector2 size;
			MenuBarPage menuBarPage = new MenuBarPage(button.Id, button.Mod.Texts, CreateWindow(native, RichText.Plain(button.ShownTitle), PageSize, out root, out size), root, size, delegate
			{
				Closed(entry2);
			}, button.OnClick)
			{
				Bar = native
			};
			try
			{
				button.Build(menuBarPage);
			}
			catch
			{
				menuBarPage.Destroy();
				throw;
			}
			entry2.Page = menuBarPage;
		}
		entry2.Page.Show();
		CenterWindow(native, entry2.Page.Window);
		entry2.Item.m_alphaTextOnHover = false;
		if (entry2.Item.m_text != null)
		{
			entry2.Item.m_text.alpha = 1f;
		}
	}

	internal static bool OpenNow(MenuBarButton button)
	{
		if (button.Build == null)
		{
			return false;
		}
		CM_MenuBar cM_MenuBar = ActiveBar();
		if (cM_MenuBar == null)
		{
			return false;
		}
		Bar bar = Track(cM_MenuBar);
		if (bar.Version != _version)
		{
			Sync(bar);
		}
		if (!bar.Entries.TryGetValue(button.Id, out Entry value))
		{
			return false;
		}
		MenuBarPage? page = value.Page;
		if (page != null && page.IsOpen)
		{
			return true;
		}
		try
		{
			Open(bar, button, value);
			return true;
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-menu-bar-menu-bar-page", "Menu bar page '" + button.Id + "' could not be opened: " + ex);
			return false;
		}
	}

	internal static void Notify(string id, Action? clicked)
	{
		if (clicked == null)
		{
			return;
		}
		try
		{
			clicked();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-menu-bar-page-click-callback-failed", "Menu bar page '" + id + "' click callback failed: " + ex);
		}
	}

	private static void Closed(Entry entry)
	{
		entry.ClosedFrame = Time.frameCount;
		if (!(entry.Item == null) && !entry.Item.WasCollected)
		{
			entry.Item.m_alphaTextOnHover = true;
			entry.Item.CheckAndSetTextAlpha();
		}
	}

	internal static void ScreenChanged()
	{
		foreach (Bar value in Bars.Values)
		{
			if (value.Native == null || value.Native.WasCollected)
			{
				continue;
			}
			foreach (Entry value2 in value.Entries.Values)
			{
				if (value2.Registration.BuildScreen != null && !(value2.Item == null) && !value2.Item.WasCollected)
				{
					bool flag = MenuScreens.IsOpen(value2.Registration);
					value2.Item.m_alphaTextOnHover = !flag;
					value2.Item.CheckAndSetTextAlpha();
					if (flag && value2.Item.m_text != null)
					{
						value2.Item.m_text.alpha = 1f;
					}
				}
			}
		}
	}

	internal static void Hidden()
	{
		MenuScreens.Update();
		foreach (Bar value in Bars.Values)
		{
			if (value.Native != null && !value.Native.WasCollected)
			{
				try
				{
					CloseAll(value);
				}
				catch (Exception ex)
				{
					Plugin.Error("ui-closing-menu-bar-pages-failed", "Closing menu bar pages failed: " + ex);
				}
			}
		}
	}

	private static void CloseAll(Bar bar)
	{
		foreach (Entry value in bar.Entries.Values)
		{
			if (value.Page != null && value.Page.IsOpen)
			{
				value.Page.Close();
			}
		}
	}

	internal static CM_ScrollWindow CreateWindow(CM_MenuBar native, string title, Vector2 windowSize, out Transform root, out Vector2 size)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(native.m_popupWindowPrefab ?? throw new InvalidOperationException("the menu bar has no pop-up window prefab"), native.transform);
		CM_ScrollWindow cM_ScrollWindow = null;
		try
		{
			gameObject.name = "ForgeUI.MenuBarPage";
			NativeUi.StripLocalization(gameObject);
			cM_ScrollWindow = gameObject.GetComponent<CM_ScrollWindow>() ?? throw new InvalidOperationException("the pop-up window prefab has no CM_ScrollWindow");
			cM_ScrollWindow.Setup(native.m_root);
			cM_ScrollWindow.SetupFromButton(new iCellMenuPopupController(native.Pointer), native.m_basePage);
			cM_ScrollWindow.SetAnchor(GuiAnchor.TopLeft);
			cM_ScrollWindow.SetPosition(new Vector2(300f, -90f));
			cM_ScrollWindow.SetSize(windowSize);
			cM_ScrollWindow.SetHeader(title);
			cM_ScrollWindow.ForcePopupLayer();
			cM_ScrollWindow.SetVisible(visible: true);
			Transform transform = cM_ScrollWindow.transform;
			SpriteRenderer background = cM_ScrollWindow.m_background;
			GameObject gameObject2 = new GameObject("ForgeUI.PageContent")
			{
				layer = gameObject.layer
			};
			gameObject2.transform.SetParent(transform, worldPositionStays: false);
			size = windowSize - new Vector2(48f, 48f);
			if (background != null)
			{
				Vector3 vector = transform.InverseTransformPoint(background.bounds.min);
				Vector3 vector2 = transform.InverseTransformPoint(background.bounds.max);
				float z = ((cM_ScrollWindow.m_contentContainer != null) ? transform.InverseTransformPoint(cM_ScrollWindow.m_contentContainer.transform.position).z : 0f);
				gameObject2.transform.localPosition = new Vector3(Math.Min(vector.x, vector2.x) + 24f, Math.Max(vector.y, vector2.y) - 24f, z);
				size = new Vector2(Math.Abs(vector2.x - vector.x) - 48f, Math.Abs(vector2.y - vector.y) - 48f);
			}
			root = gameObject2.transform;
			cM_ScrollWindow.SetVisible(visible: false);
			return cM_ScrollWindow;
		}
		catch
		{
			if (cM_ScrollWindow != null)
			{
				MenuBarPage.RemoveListener(native.m_basePage, cM_ScrollWindow.Pointer);
			}
			gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(gameObject);
			throw;
		}
	}

	private static void CenterWindow(CM_MenuBar native, CM_ScrollWindow window)
	{
		(float, float)? tuple = ButtonSpan(native);
		SpriteRenderer background = window.m_background;
		if (tuple.HasValue && !(background == null))
		{
			float x = native.transform.InverseTransformPoint(background.bounds.min).x;
			float x2 = native.transform.InverseTransformPoint(background.bounds.max).x;
			float x3 = (tuple.Value.Item1 + tuple.Value.Item2) / 2f - (x + x2) / 2f;
			Transform transform = window.transform;
			transform.localPosition += transform.parent.InverseTransformVector(native.transform.TransformVector(new Vector3(x3, 0f, 0f)));
		}
	}

	private static (float Left, float Right)? ButtonSpan(CM_MenuBar native)
	{
		CM_MenuBar native2 = native;
		float left = float.PositiveInfinity;
		float right = float.NegativeInfinity;
		Include(native2.m_settings);
		Include(native2.m_rundown);
		Include(native2.m_loadout);
		Include(native2.m_exitLobbyAndExpedition);
		Include(native2.m_returnToLobby);
		Include(native2.m_quitGame);
		if (!(left < right))
		{
			return null;
		}
		return (left, right);
		void Include(CM_MenuBarItem? item)
		{
			if (!(item == null) && item.gameObject.activeSelf && !(item.m_collider == null))
			{
				left = Math.Min(left, native2.transform.InverseTransformPoint(item.m_collider.bounds.min).x);
				right = Math.Max(right, native2.transform.InverseTransformPoint(item.m_collider.bounds.max).x);
			}
		}
	}
}
