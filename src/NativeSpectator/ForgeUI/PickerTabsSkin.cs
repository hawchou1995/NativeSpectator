using System;
using System.Collections.Generic;
using CellMenu;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class PickerTabsSkin
{
	private readonly List<(CM_ScrollWindowHeader Header, MenuCanvas? Canvas)> _tabs = new List<(CM_ScrollWindowHeader, MenuCanvas)>();

	internal void Draw(CM_ScrollWindow window, IReadOnlyList<string> names, int current)
	{
		Il2CppReferenceArray<CM_ScrollWindowHeader> headers = window.m_headers;
		int num = ((headers != null) ? Math.Min(names.Count, headers.Length) : 0);
		for (int i = 0; i < num; i++)
		{
			CM_ScrollWindowHeader cM_ScrollWindowHeader = headers[i];
			if (cM_ScrollWindowHeader == null)
			{
				continue;
			}
			if (i == _tabs.Count)
			{
				_tabs.Add((cM_ScrollWindowHeader, Make(cM_ScrollWindowHeader)));
			}
			else if (_tabs[i].Header.Pointer != cM_ScrollWindowHeader.Pointer)
			{
				_tabs[i].Canvas?.Destroy();
				_tabs[i] = (cM_ScrollWindowHeader, Make(cM_ScrollWindowHeader));
			}
			MenuCanvas item = _tabs[i].Canvas;
			if (item != null && item.Alive)
			{
				item.SilenceOriginalTexts();
				Rect rect = PickerSkin.Box(cM_ScrollWindowHeader, new Rect(-120f, -22f, 240f, 44f));
				bool num2 = i == current;
				float num3 = Math.Min(12f, rect.height * 0.3f);
				item.Begin();
				if (num2)
				{
					Rect box = Rect.MinMaxRect(rect.xMin, rect.yMin - 6f, rect.xMax, rect.yMax);
					item.Plate(box, num3, MenuLook.Raised);
					item.Frame(box, num3, MenuLook.Line);
					item.Rect(Rect.MinMaxRect(rect.xMin + num3, rect.yMax - 4f, rect.xMax - 3f, rect.yMax - 1f), MenuLook.Amber);
					item.Text(names[i], rect.xMin + 16f, rect.center.y, rect.height * 0.42f, MenuLook.Line, HudAlign.Left, rect.width - 28f);
				}
				else
				{
					Rect box2 = Rect.MinMaxRect(rect.xMin, rect.yMin + 2f, rect.xMax, rect.yMax - 4f);
					item.Plate(box2, num3, MenuLook.Ink);
					item.Frame(box2, num3, MenuLook.LineDim);
					item.Text(names[i], rect.xMin + 16f, box2.center.y, rect.height * 0.38f, MenuLook.Dim, HudAlign.Left, rect.width - 28f);
				}
				item.End();
			}
		}
		for (int j = num; j < _tabs.Count; j++)
		{
			_tabs[j].Canvas?.Clear();
		}
	}

	private static MenuCanvas? Make(CM_ScrollWindowHeader header)
	{
		SpriteRenderer componentInChildren = header.GetComponentInChildren<SpriteRenderer>(includeInactive: true);
		TextMeshPro componentInChildren2 = header.GetComponentInChildren<TextMeshPro>(includeInactive: true);
		if (componentInChildren == null || componentInChildren2 == null)
		{
			Plugin.Error("ui-picker-tab-has-no-sprite", "A picker tab has no sprite or text to draw with; it shows the game's tab.");
			return null;
		}
		MenuCanvas menuCanvas = new MenuCanvas(header.transform, "ForgeUI.Tab", componentInChildren, componentInChildren2, MenuCanvas.TopOrder(header) + 1);
		menuCanvas.VeilOriginals();
		return menuCanvas;
	}

	internal void Destroy()
	{
		foreach (var tab in _tabs)
		{
			tab.Canvas?.Destroy();
		}
		_tabs.Clear();
	}
}
