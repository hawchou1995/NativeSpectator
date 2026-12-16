using System;
using CellMenu;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class MenuItemTooltip
{
	private readonly MenuCanvas _canvas;

	private readonly Rect _box;

	private readonly Rect _bounds;

	private string? _shown;

	private MenuItemTooltip(MenuCanvas canvas, Rect box, Rect bounds)
	{
		_canvas = canvas;
		_box = box;
		_bounds = bounds;
	}

	internal static MenuItemTooltip? On(CM_Item item, Func<Rect, Rect> bounds)
	{
		SpriteRenderer componentInChildren = item.GetComponentInChildren<SpriteRenderer>(includeInactive: true);
		TextMeshPro componentInChildren2 = item.GetComponentInChildren<TextMeshPro>(includeInactive: true);
		if (componentInChildren == null || componentInChildren2 == null)
		{
			Plugin.Error("ui-menu-bar-button-has-no-sprite", "Menu item '" + item.gameObject.name + "' has no sprite or text to draw a tooltip with; it shows none.");
			return null;
		}
		Rect rect = MenuCanvas.BoxIn(item.transform, item.GetComponent<BoxCollider2D>() ?? item.GetComponentInChildren<BoxCollider2D>(includeInactive: true), new Rect(0f, -20f, 160f, 40f));
		return new MenuItemTooltip(new MenuCanvas(item.transform, "ForgeUI.ItemTooltip", componentInChildren, componentInChildren2, MenuCanvas.TopOrder(item) + 5), rect, bounds(rect));
	}

	internal void Show(string? text, bool hover)
	{
		string text2 = ((hover && !string.IsNullOrEmpty(text)) ? text : null);
		if (!(text2 == _shown) && _canvas.Alive)
		{
			_shown = text2;
			_canvas.Begin();
			if (text2 != null)
			{
				MenuTooltip.Draw(_canvas, _box, text2, _box.Height() * 0.42f, _bounds);
			}
			_canvas.End();
		}
	}

	internal void Destroy()
	{
		_canvas.Destroy();
	}
}
