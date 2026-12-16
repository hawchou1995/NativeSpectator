using System;
using System.Collections.Generic;
using CellMenu;
using ForgeCore;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

internal static class MenuScreens
{
	[PatchGroup(PatchGroup.MenuScreen)]
	[HarmonyPatch(typeof(MainMenuGuiLayer), "ChangePage")]
	private static class PageChange
	{
		[HarmonyPrefix]
		private static void Prefix()
		{
			PageChanging();
		}
	}

	private static MenuBarButton? _button;

	private static MenuScreen? _open;

	private static CM_PageSettings? _page;

	private static readonly System.Collections.Generic.List<GameObject> PutAway = new System.Collections.Generic.List<GameObject>();

	private static bool _switching;

	private static string _toast = "";

	private static NoticeTone _toastTone;

	private static float _toastUntil = -1f;

	private static string? _toastAction;

	private static Action? _toastDo;

	private const float AskSeconds = 5f;

	private static string? _asking;

	private static MenuScreenWindow? _askingIn;

	private static float _askUntil;

	private static MenuScreen? _coveredFor;

	private static int _coveredPopups;

	private static readonly CM_ScrollWindow?[] Popups = new CM_ScrollWindow[3];

	private static MenuScreen? _barFor;

	private static CM_MenuBar? _bar;

	private static float _barRetryAt;

	private static readonly System.Collections.Generic.List<GameObject> Yielded = new System.Collections.Generic.List<GameObject>();

	internal static MenuScreen? Current => _open;

	internal static bool ToastShowing
	{
		get
		{
			if (_toast.Length > 0)
			{
				return Frame.UnscaledTime < _toastUntil;
			}
			return false;
		}
	}

	internal static bool IsOpen(MenuBarButton button)
	{
		if (_open != null)
		{
			return _button == button;
		}
		return false;
	}

	internal static void Toast(string text, NoticeTone tone, float seconds, string? action, Action? onAction)
	{
		_toast = text ?? "";
		_toastTone = tone;
		_toastUntil = Frame.UnscaledTime + Math.Max(0.5f, seconds);
		_toastAction = action;
		_toastDo = onAction;
		_open?.Retoast();
	}

	internal static void ShowToast(MenuScreen screen)
	{
		if (ToastShowing)
		{
			screen.ShowToast(_toast, _toastTone, _toastAction, _toastDo);
		}
	}

	internal static void CloseToast()
	{
		ClearToast();
		_open?.Retoast();
	}

	private static void ClearToast()
	{
		_toast = "";
		_toastUntil = -1f;
		_toastAction = null;
		_toastDo = null;
	}

	internal static bool Asking(string id, MenuScreenWindow window)
	{
		if (_asking != id)
		{
			return false;
		}
		_askingIn = window;
		return true;
	}

	internal static void Ask(string id, MenuScreenWindow window)
	{
		_asking = id;
		_askingIn = window;
		_askUntil = Frame.UnscaledTime + 5f;
		Redraw(window);
	}

	internal static bool StopAsking(out MenuScreenWindow? window)
	{
		bool result = _asking != null;
		window = _askingIn;
		_asking = null;
		_askingIn = null;
		return result;
	}

	internal static void Redraw(MenuScreenWindow? window)
	{
		if (window == null)
		{
			Rebuild();
		}
		else if (window.Shown)
		{
			if (window.Refillable)
			{
				window.Refresh();
			}
			else
			{
				Rebuild();
			}
		}
	}

	internal static void Adopted(GameObject go)
	{
		if (Yielded.Count != 0 && go.activeSelf)
		{
			go.SetActive(value: false);
			Yielded.Add(go);
		}
	}

	internal static void Forget(GameObject go)
	{
		Yielded.Remove(go);
	}

	internal static bool Open(MenuBarButton button)
	{
		MainMenuGuiLayer mainMenuLayer = GuiManager.MainMenuLayer;
		if (mainMenuLayer == null || button.BuildScreen == null)
		{
			return false;
		}
		CM_PageSettings cM_PageSettings = mainMenuLayer.GetPage(eCM_MenuPage.CMP_SETTINGS)?.TryCast<CM_PageSettings>();
		if ((object)cM_PageSettings == null)
		{
			return false;
		}
		Close();
		if (mainMenuLayer.m_currentPageEnum != eCM_MenuPage.CMP_SETTINGS)
		{
			_switching = true;
			try
			{
				mainMenuLayer.ChangePage(eCM_MenuPage.CMP_SETTINGS);
			}
			finally
			{
				_switching = false;
			}
		}
		_button = button;
		_page = cM_PageSettings;
		Build();
		return _open != null;
	}

	internal static void Rebuild()
	{
		if (_button == null || _page == null)
		{
			return;
		}
		System.Collections.Generic.List<(string, float)> list = new System.Collections.Generic.List<(string, float)>();
		if (_open != null)
		{
			foreach (MenuScreenWindow window in _open.Windows)
			{
				list.Add((window.Header, window.Scrolled));
			}
		}
		Discard();
		Build();
		if (_open == null)
		{
			return;
		}
		System.Collections.Generic.IReadOnlyList<MenuScreenWindow> windows = _open.Windows;
		for (int i = 0; i < windows.Count && i < list.Count; i++)
		{
			if (windows[i].Header == list[i].Item1)
			{
				windows[i].ScrollTo(list[i].Item2);
			}
		}
	}

	private static void Build()
	{
		CM_PageSettings page = _page;
		MenuScreen menuScreen;
		try
		{
			menuScreen = Templates(page, _button.Mod.Texts);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-menu-screen-cannot-be-shown", "Menu screen '" + _button.Id + "' cannot be shown: " + ex);
			Restore();
			_button = null;
			return;
		}
		try
		{
			_button.BuildScreen(menuScreen);
			menuScreen.Finish();
		}
		catch (Exception ex2)
		{
			Plugin.Error("ui-menu-screen-could-not-be-built", "Menu screen '" + _button.Id + "' could not be built: " + ex2);
			Teardown(menuScreen);
			Restore();
			_button = null;
			return;
		}
		_open = menuScreen;
		Hide();
		MenuBar.ScreenChanged();
	}

	private static MenuScreen Templates(CM_PageSettings page, UITexts texts)
	{
		RectTransform rectTransform = page.m_movingContentHolder ?? throw new InvalidOperationException("the settings page has no content holder");
		GameObject gameObject = null;
		GameObject gameObject2 = null;
		for (int i = 0; i < rectTransform.childCount; i++)
		{
			GameObject gameObject3 = rectTransform.GetChild(i).gameObject;
			if (!gameObject3.name.StartsWith("ForgeUI.", StringComparison.Ordinal))
			{
				if (gameObject2 == null && gameObject3.name.StartsWith("CM_RedButtonFramed", StringComparison.Ordinal))
				{
					gameObject2 = gameObject3;
				}
				else if (gameObject == null && gameObject3.name.StartsWith("CM_ButtonFramed", StringComparison.Ordinal))
				{
					gameObject = gameObject3;
				}
			}
		}
		Il2CppSystem.Collections.Generic.List<CM_ScrollWindow> allSettingsWindows = page.m_allSettingsWindows;
		CM_ScrollWindow cM_ScrollWindow = ((allSettingsWindows != null && allSettingsWindows.Count > 0) ? allSettingsWindows[0] : null);
		if (gameObject == null || cM_ScrollWindow == null)
		{
			throw new InvalidOperationException("the settings page has not built its sections and windows yet");
		}
		CM_SettingsItem cM_SettingsItem = null;
		foreach (CM_SettingsItem componentsInChild in cM_ScrollWindow.GetComponentsInChildren<CM_SettingsItem>(includeInactive: true))
		{
			if (cM_SettingsItem == null || (componentsInChild.m_inputAlign != null && componentsInChild.m_inputAlign.childCount > 0))
			{
				cM_SettingsItem = componentsInChild;
				if (componentsInChild.m_inputAlign != null && componentsInChild.m_inputAlign.childCount > 0)
				{
					break;
				}
			}
		}
		if (cM_SettingsItem == null)
		{
			throw new InvalidOperationException("the settings window has no rows to copy");
		}
		return new MenuScreen(page, rectTransform, texts, gameObject, gameObject2, cM_ScrollWindow, cM_SettingsItem);
	}

	internal static void Update()
	{
		if (_open == null)
		{
			return;
		}
		if (_page == null || _page.WasCollected || !_page.gameObject.activeInHierarchy)
		{
			Close();
			return;
		}
		if (_toastUntil >= 0f && Frame.UnscaledTime >= _toastUntil)
		{
			CloseToast();
		}
		if (_asking != null && Frame.UnscaledTime >= _askUntil && StopAsking(out MenuScreenWindow window))
		{
			Redraw(window);
		}
		if (_open != null)
		{
			Yield(Frame.Focus == eFocusState.GlobalPopupMessage);
			Hide();
			_open.Hold();
			_open.ShowTips();
			Cover(_open);
		}
	}

	private static void Cover(MenuScreen screen)
	{
		if (_barFor != screen || (((object)_bar == null) ? (Frame.UnscaledTime >= _barRetryAt) : NativeObjects.Gone(_bar)))
		{
			_barFor = screen;
			_bar = screen.Page.GetComponentInChildren<CM_MenuBar>();
			if (_bar == null)
			{
				_bar = null;
				_barRetryAt = Frame.UnscaledTime + 1f;
			}
		}
		CM_MenuBar bar = _bar;
		if (bar == null)
		{
			return;
		}
		Popups[0] = bar.m_popupQuit;
		Popups[1] = bar.m_popupExitLobby;
		Popups[2] = bar.m_popupReturnToLobby;
		int num = 0;
		for (int i = 0; i < Popups.Length; i++)
		{
			CM_ScrollWindow cM_ScrollWindow = Popups[i];
			if ((object)cM_ScrollWindow != null && !cM_ScrollWindow.WasCollected && cM_ScrollWindow.IsVisible)
			{
				num |= 1 << i;
			}
		}
		if (num == 0)
		{
			_coveredPopups = 0;
		}
		else if (_coveredFor != screen || _coveredPopups != num)
		{
			_coveredFor = screen;
			_coveredPopups = num;
			Raise(screen, num);
			Array.Clear(Popups, 0, Popups.Length);
		}
	}

	private static void Raise(MenuScreen screen, int up)
	{
		int sortingLayerID = 0;
		int num = int.MinValue;
		int num2 = int.MinValue;
		foreach (GameObject item in screen.Created)
		{
			if (item == null || item.WasCollected)
			{
				continue;
			}
			foreach (Renderer componentsInChild in item.GetComponentsInChildren<Renderer>(includeInactive: false))
			{
				int sortingLayerID2 = componentsInChild.sortingLayerID;
				int layerValueFromID = SortingLayer.GetLayerValueFromID(sortingLayerID2);
				if (layerValueFromID > num2)
				{
					num2 = layerValueFromID;
					sortingLayerID = sortingLayerID2;
					num = componentsInChild.sortingOrder;
				}
				else if (layerValueFromID == num2)
				{
					num = Math.Max(num, componentsInChild.sortingOrder);
				}
			}
		}
		if (num2 == int.MinValue)
		{
			return;
		}
		for (int i = 0; i < Popups.Length; i++)
		{
			if ((up & (1 << i)) == 0)
			{
				continue;
			}
			Il2CppArrayBase<Renderer> componentsInChildren = Popups[i].GetComponentsInChildren<Renderer>(includeInactive: true);
			int num3 = int.MaxValue;
			foreach (Renderer item2 in componentsInChildren)
			{
				num3 = Math.Min(num3, item2.sortingOrder);
			}
			foreach (Renderer item3 in componentsInChildren)
			{
				item3.sortingLayerID = sortingLayerID;
				item3.sortingOrder += num + 1 - num3;
			}
		}
	}

	private static void Yield(bool popup)
	{
		if (popup)
		{
			if (Yielded.Count > 0 || _open == null)
			{
				return;
			}
			{
				foreach (GameObject item in _open.Created)
				{
					if (item != null && !item.WasCollected && item.activeSelf)
					{
						item.SetActive(value: false);
						Yielded.Add(item);
					}
				}
				return;
			}
		}
		foreach (GameObject item2 in Yielded)
		{
			if (item2 != null && !item2.WasCollected)
			{
				item2.SetActive(value: true);
			}
		}
		Yielded.Clear();
	}

	internal static void Close()
	{
		_asking = null;
		_askingIn = null;
		if (_open != null)
		{
			ClearToast();
			Discard();
			Restore();
			_button = null;
			_page = null;
			MenuBar.ScreenChanged();
		}
	}

	private static void Discard()
	{
		if (_open != null)
		{
			Teardown(_open);
			_open = null;
		}
	}

	private static void Teardown(MenuScreen screen)
	{
		foreach (RouteKey route in screen.Routes)
		{
			Input.Unroute(route);
		}
		screen.Routes.Clear();
		foreach (GameObject item in screen.Created)
		{
			if (item != null && !item.WasCollected)
			{
				item.SetActive(value: false);
				UnityEngine.Object.Destroy(item);
			}
		}
		screen.Created.Clear();
		screen.Mine.Clear();
		Yielded.Clear();
	}

	private static void Hide()
	{
		RectTransform rectTransform = _page?.m_movingContentHolder;
		if (rectTransform == null || _open == null)
		{
			return;
		}
		IntPtr intPtr = ((_page.m_resolutionHolder != null) ? _page.m_resolutionHolder.gameObject.Pointer : IntPtr.Zero);
		IntPtr intPtr2 = ((_page.m_tooltip != null) ? _page.m_tooltip.gameObject.Pointer : IntPtr.Zero);
		for (int i = 0; i < rectTransform.childCount; i++)
		{
			GameObject gameObject = rectTransform.GetChild(i).gameObject;
			if (gameObject.activeSelf && !(gameObject.Pointer == intPtr) && !(gameObject.Pointer == intPtr2) && !_open.Mine.Contains(gameObject.Pointer))
			{
				gameObject.SetActive(value: false);
				PutAway.Add(gameObject);
			}
		}
	}

	private static void Restore()
	{
		foreach (GameObject item in PutAway)
		{
			if (item != null && !item.WasCollected)
			{
				item.SetActive(value: true);
			}
		}
		PutAway.Clear();
	}

	internal static void PageChanging()
	{
		if (_switching)
		{
			return;
		}
		try
		{
			Close();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-closing-menu-screen-failed", "Closing the menu screen failed: " + ex);
		}
	}
}
