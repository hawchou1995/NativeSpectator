using System;
using System.Collections.Generic;
using CellMenu;
using ForgeVisual;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public sealed class MenuBarPage
{
	private readonly Action _closed;

	private readonly System.Collections.Generic.List<RouteKey> _routes = new System.Collections.Generic.List<RouteKey>();

	private readonly CM_PageBase? _nativePage;

	private readonly IntPtr _listener;

	private readonly UITexts _texts;

	private static UnityEngine.Sprite? _white;

	private bool _layered;

	private bool _overflowLogged;

	public string Id { get; }

	public CM_ScrollWindow Window { get; }

	public Transform Root { get; }

	public Vector2 Size { get; }

	public bool IsOpen { get; private set; }

	internal CM_MenuBar? Bar { get; set; }

	public float Cursor { get; set; }

	internal MenuBarPage(string id, UITexts texts, CM_ScrollWindow window, Transform root, Vector2 size, Action closed, Action? clicked)
	{
		string id2 = id;
		Action clicked2 = clicked;
		MenuBarPage menuBarPage = this;
		Id = id2;
		_texts = texts;
		Window = window;
		Root = root;
		Size = size;
		_closed = closed;
		_nativePage = window.m_pageBase;
		_listener = window.Pointer;
		foreach (CM_Item componentsInChild in window.GetComponentsInChildren<CM_Item>(includeInactive: true))
		{
			if (componentsInChild.gameObject.name.Contains("Cross", StringComparison.OrdinalIgnoreCase))
			{
				_routes.Add(Input.Route(componentsInChild, delegate
				{
					MenuBar.Notify(id2, clicked2);
					menuBarPage.Close();
				}, null));
			}
		}
	}

	public void AddLabel(UIText text, float x, float y, float width)
	{
		TextMeshPro textMeshPro = AddText(text);
		float num = Math.Max(0.0001f, textMeshPro.transform.localScale.x);
		textMeshPro.enableWordWrapping = false;
		textMeshPro.overflowMode = TextOverflowModes.Ellipsis;
		textMeshPro.rectTransform.sizeDelta = new Vector2(width / num, textMeshPro.rectTransform.sizeDelta.y);
		textMeshPro.transform.localPosition = new Vector3(x, y, 0f);
	}

	public CM_MenuBarItem AddButton(UIText text, float x, float y, Action onClick, float maxWidth = 560f)
	{
		Action onClick2 = onClick;
		if (onClick2 == null)
		{
			throw new ArgumentNullException("onClick");
		}
		CM_MenuBar cM_MenuBar = Bar ?? throw new InvalidOperationException("menu bar page '" + Id + "' has no menu bar");
		GameObject gameObject = UnityEngine.Object.Instantiate(cM_MenuBar.m_menuBarItemPrefab ?? throw new InvalidOperationException("the menu bar has no item prefab"), Root);
		gameObject.name = "ForgeUI.PageButton";
		NativeUi.StripLocalization(gameObject);
		CM_MenuBarItem cM_MenuBarItem = gameObject.GetComponent<CM_MenuBarItem>() ?? throw new InvalidOperationException("the menu bar item prefab has no CM_MenuBarItem");
		cM_MenuBarItem.Setup(cM_MenuBar.m_root, eCM_MenuPage.CMP_NONE);
		cM_MenuBarItem.m_alphaTextOnHover = true;
		cM_MenuBarItem.SetText((text ?? UIText.Empty).In(_texts));
		cM_MenuBarItem.CorrectSizeToText(0f, maxWidth);
		cM_MenuBarItem.CheckAndSetTextAlpha();
		gameObject.transform.localPosition = new Vector3(x, y + cM_MenuBarItem.GetSize().y / 2f, 0f);
		gameObject.transform.localRotation = Quaternion.identity;
		_routes.Add(Input.Route(cM_MenuBarItem, delegate
		{
			try
			{
				onClick2();
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-menu-bar-page-button-failed", "Menu bar page '" + Id + "' button failed: " + ex);
			}
		}, null));
		return cM_MenuBarItem;
	}

	public void AddRect(float x, float y, float width, float height, Color colour)
	{
		SpriteRenderer spriteRenderer = Fill(Root, colour, 1);
		spriteRenderer.transform.localPosition = new Vector3(x + width / 2f, y - height / 2f, 0f);
		spriteRenderer.transform.localScale = new Vector3(width, height, 1f);
	}

	internal SpriteRenderer Fill(Transform parent, Color colour, int order)
	{
		Texture2D white = SolidTextures.White;
		if (_white == null || _white.WasCollected)
		{
			_white = UnityEngine.Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
		}
		GameObject gameObject = new GameObject("ForgeUI.PageFill");
		gameObject.layer = Window.gameObject.layer;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		SpriteRenderer spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
		spriteRenderer.sprite = _white;
		spriteRenderer.color = colour;
		SpriteRenderer background = Window.m_background;
		if (background != null)
		{
			spriteRenderer.sharedMaterial = background.sharedMaterial;
			spriteRenderer.sortingLayerID = background.sortingLayerID;
			spriteRenderer.sortingOrder = background.sortingOrder + order;
		}
		return spriteRenderer;
	}

	public TextMeshPro AddText(UIText text)
	{
		Il2CppReferenceArray<CM_ScrollWindowHeader> headers = Window.m_headers;
		TextMeshPro textMeshPro = ((headers != null && headers.Length > 0 && headers[0] != null) ? headers[0].GetComponentInChildren<TextMeshPro>(includeInactive: true) : null);
		if (textMeshPro == null)
		{
			throw new InvalidOperationException("menu bar page '" + Id + "' has no heading text to copy");
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(textMeshPro.gameObject, Root);
		gameObject.name = "ForgeUI.PageText";
		NativeUi.StripLocalization(gameObject);
		if (!gameObject.activeSelf)
		{
			gameObject.SetActive(value: true);
		}
		TextMeshPro obj = gameObject.GetComponent<TextMeshPro>() ?? throw new InvalidOperationException("the heading text copy has no TextMeshPro");
		float num = textMeshPro.transform.lossyScale.x / Math.Max(0.0001f, Root.lossyScale.x);
		gameObject.transform.localScale = new Vector3(num, num, 1f);
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localPosition = Vector3.zero;
		obj.rectTransform.pivot = new Vector2(0f, 1f);
		obj.rectTransform.sizeDelta = new Vector2(Size.x / Math.Max(0.0001f, num), Size.y / Math.Max(0.0001f, num));
		obj.alignment = TextAlignmentOptions.TopLeft;
		obj.richText = true;
		obj.enableAutoSizing = false;
		obj.enableWordWrapping = true;
		obj.overflowMode = TextOverflowModes.Overflow;
		obj.SetText((text ?? UIText.Empty).In(_texts));
		return obj;
	}

	public void Close()
	{
		if (IsOpen)
		{
			IsOpen = false;
			if (Window != null && !Window.WasCollected)
			{
				Window.SetVisible(visible: false);
			}
			_closed();
		}
	}

	internal void Raise(int steps)
	{
		foreach (Renderer componentsInChild in Window.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			componentsInChild.sortingOrder += steps;
		}
	}

	internal void Show()
	{
		Window.SetVisible(visible: true);
		if (!_layered && Window.m_background != null)
		{
			_layered = true;
			SpriteRenderer background = Window.m_background;
			foreach (Renderer componentsInChild in Window.GetComponentsInChildren<Renderer>(includeInactive: true))
			{
				if (componentsInChild.Pointer != background.Pointer && componentsInChild.gameObject.name != "ForgeUI.PageFill" && componentsInChild.sortingLayerID == background.sortingLayerID && componentsInChild.sortingOrder >= background.sortingOrder)
				{
					componentsInChild.sortingOrder += 2;
				}
			}
		}
		Window.UpdatePopupChildItems();
		IsOpen = true;
	}

	internal void SetTitle(string title)
	{
		if (Window != null && !Window.WasCollected)
		{
			Window.SetHeader(RichText.Plain(title));
		}
	}

	internal void Destroy()
	{
		foreach (RouteKey route in _routes)
		{
			Input.Unroute(route);
		}
		_routes.Clear();
		Close();
		RemoveListener(_nativePage, _listener);
		if (Window != null && !Window.WasCollected)
		{
			UnityEngine.Object.Destroy(Window.gameObject);
		}
	}

	internal static void RemoveListener(CM_PageBase? page, IntPtr listener)
	{
		if (!(page != null) || page.WasCollected || page.m_clickAnywhereListeners == null)
		{
			return;
		}
		Il2CppSystem.Collections.Generic.List<iCellMenuCursorInputAnywhereItem> clickAnywhereListeners = page.m_clickAnywhereListeners;
		for (int num = clickAnywhereListeners.Count - 1; num >= 0; num--)
		{
			iCellMenuCursorInputAnywhereItem iCellMenuCursorInputAnywhereItem = clickAnywhereListeners[num];
			if (iCellMenuCursorInputAnywhereItem != null && iCellMenuCursorInputAnywhereItem.Pointer == listener)
			{
				clickAnywhereListeners.RemoveAt(num);
			}
		}
	}

	public void AddRow(UIText label, UIText value, float gap = 8f)
	{
		TextMeshPro textMeshPro = AddText(label);
		TextMeshPro textMeshPro2 = AddText(value);
		float num = Size.x * 0.6f;
		float val = Place(textMeshPro, 0f, num - 12f);
		float val2 = Place(textMeshPro2, num, Size.x - num);
		textMeshPro2.alignment = TextAlignmentOptions.TopRight;
		textMeshPro.transform.localPosition = new Vector3(0f, Cursor, 0f);
		textMeshPro2.transform.localPosition = new Vector3(num, Cursor, 0f);
		Advance(Math.Max(val, val2) + gap);
	}

	private float Place(TextMeshPro label, float x, float width)
	{
		float num = Math.Max(0.0001f, label.transform.localScale.x);
		label.rectTransform.sizeDelta = new Vector2(width / num, label.rectTransform.sizeDelta.y);
		float num2 = label.GetPreferredValues(label.text, width / num, float.PositiveInfinity).y * num;
		label.rectTransform.sizeDelta = new Vector2(width / num, num2 / num);
		return num2;
	}

	private void Advance(float amount)
	{
		Cursor -= amount;
		if (0f - Cursor > Size.y && !_overflowLogged)
		{
			_overflowLogged = true;
			Plugin.Error("ui-menu-bar-page-has-more-text", "Menu bar page '" + Id + "' has more text than fits the window (" + NativeUi.F(Size.y) + " units tall); the rest is cut off.");
		}
	}
}
