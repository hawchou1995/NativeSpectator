using System;
using CellMenu;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class LobbyButtonSkin
{
	private static readonly Color Plate = new Color(0.03f, 0.04f, 0.047f, 0.86f);

	private static readonly Color PlateHover = new Color(0.09f, 0.115f, 0.13f, 0.92f);

	private readonly MenuCanvas _canvas;

	private readonly Rect _full;

	private Rect _box;

	private LobbyButtonSkin(MenuCanvas canvas, Rect box)
	{
		_canvas = canvas;
		_full = (_box = box);
	}

	internal void Shape(float share, float squash)
	{
		float num = _full.Height() * squash;
		_box = new Rect(_full.XMin(), _full.CenterY() - num / 2f, _full.Width() * share, num);
	}

	internal static LobbyButtonSkin? On(CM_LobbyScrollItem item)
	{
		Il2CppArrayBase<SpriteRenderer> componentsInChildren = item.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
		Il2CppArrayBase<TextMeshPro> componentsInChildren2 = item.GetComponentsInChildren<TextMeshPro>(includeInactive: true);
		if (componentsInChildren.Length == 0 || componentsInChildren2.Length == 0)
		{
			Plugin.Error("ui-lobby-button-copy-has-no-sprite", "A lobby button copy has no sprite or text to draw with; it shows as the APPAREL button.");
			return null;
		}
		int order = MenuCanvas.TopOrder(item) + 1;
		Rect box = MenuCanvas.BoxIn(item.transform, item.m_collider ?? item.GetComponent<BoxCollider2D>(), new Rect(-225f, -27.5f, 450f, 55f));
		MenuCanvas menuCanvas = new MenuCanvas(item.transform, "ForgeUI.ButtonLook", componentsInChildren[0], componentsInChildren2[0], order);
		foreach (TextMeshPro item2 in componentsInChildren2)
		{
			NativeUi.SetText(item2, "");
			item2.enabled = false;
		}
		menuCanvas.VeilOriginals();
		return new LobbyButtonSkin(menuCanvas, box);
	}

	internal void Draw(string title, string? note, bool hover, string? tip)
	{
		Rect box = _box;
		float num = box.Height();
		float num2 = Math.Min(14f, num * 0.26f);
		MenuCanvas canvas = _canvas;
		canvas.Begin();
		canvas.Plate(box, num2, hover ? PlateHover : Plate);
		canvas.Frame(box, num2, hover ? MenuLook.Line : MenuLook.Faded(MenuLook.Line, 0.92f));
		canvas.Picture(UIKitSprites.CornerBand, new Rect(box.XMin(), box.YMax() - 2f * num2, 2f * num2, 2f * num2), MenuLook.Line);
		float num3 = 0f;
		if (!string.IsNullOrEmpty(note))
		{
			float num4 = canvas.TextWidth(note, num * 0.34f);
			float num5 = box.Width() - 2f * Math.Max(num4 + num * 0.3f + num * 0.4f, 2f * num2);
			if (num4 <= box.Width() * 0.3f && canvas.TextWidth(title, num * 0.5f) <= num5)
			{
				num3 = canvas.Text(note, box.XMax() - num * 0.4f, box.CenterY(), num * 0.34f, MenuLook.Dim, HudAlign.Right, box.Width() * 0.3f) + num * 0.3f;
			}
		}
		float fit = box.Width() - 2f * Math.Max(num3 + num * 0.4f, 2f * num2);
		canvas.Text(title, box.CenterX(), box.CenterY(), num * 0.5f, MenuLook.Line, HudAlign.Centre, fit);
		if (tip != null)
		{
			MenuTooltip.Draw(canvas, box, tip, num * 0.36f, new Rect(box.XMin() - box.Width(), box.YMin() - 4f * num, 3f * box.Width(), 9f * num));
		}
		canvas.End();
	}
}
