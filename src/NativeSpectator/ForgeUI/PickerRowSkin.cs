using System;
using CellMenu;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class PickerRowSkin
{
	private readonly MenuCanvas _canvas;

	private readonly CM_LobbyScrollItem _card;

	private BoxCollider2D? _box;

	internal bool Grew => _canvas.TakeGrown();

	internal Rect Active { get; private set; }

	internal Transform Space => _card.transform;

	private PickerRowSkin(MenuCanvas canvas, CM_LobbyScrollItem card)
	{
		_canvas = canvas;
		_card = card;
	}

	internal bool Cull(float bottom, float top, out bool shown)
	{
		shown = false;
		if (_box == null || _box.WasCollected)
		{
			_box = _card.GetComponent<BoxCollider2D>() ?? _card.GetComponentInChildren<BoxCollider2D>(includeInactive: true);
		}
		if (_box == null)
		{
			return false;
		}
		Transform transform = _box.transform;
		float y = transform.TransformPoint(new Vector3(0f, _box.offset.y - _box.size.y / 2f, 0f)).y;
		float y2 = transform.TransformPoint(new Vector3(0f, _box.offset.y + _box.size.y / 2f, 0f)).y;
		float num = Math.Min(y, y2);
		float num2 = Math.Max(y, y2);
		float num3 = (num2 - num) * 0.02f;
		bool flag = num2 <= bottom || num >= top;
		shown = !flag;
		_canvas.Show(!flag);
		return num < bottom - num3;
	}

	internal void DrawControl(UIControl control, bool focus, bool held, float listRight)
	{
		_canvas.Begin();
		Active = MenuControlLook.Row(_canvas, RowBox(listRight), control, focus, held);
		_canvas.End();
	}

	private Rect RowBox(float listRight)
	{
		Rect rect = PickerSkin.Box(_card, new Rect(-400f, -60f, 800f, 120f));
		Transform transform = _card.transform;
		Vector3 position = transform.position;
		float x = transform.InverseTransformPoint(new Vector3(listRight, position.y, position.z)).x;
		float num = rect.XMin();
		float num2 = rect.YMin();
		float num3 = rect.YMax();
		if (x < rect.XMax())
		{
			rect = Rect.MinMaxRect(num, num2, Math.Max(num + num3 - num2, x), num3);
		}
		return MenuCanvas.Inset(rect, 2f);
	}

	internal static PickerRowSkin? On(CM_LobbyScrollItem card)
	{
		SpriteRenderer componentInChildren = card.GetComponentInChildren<SpriteRenderer>(includeInactive: true);
		TextMeshPro textMeshPro = card.m_nameText ?? card.GetComponentInChildren<TextMeshPro>(includeInactive: true);
		if (componentInChildren == null || textMeshPro == null)
		{
			Plugin.Error("ui-picker-card-has-no-sprite", "A picker card has no sprite or text to draw its row with; it shows the game's card.");
			return null;
		}
		MenuCanvas menuCanvas = new MenuCanvas(card.transform, "ForgeUI.Row", componentInChildren, textMeshPro, MenuCanvas.TopOrder(card) + 1);
		menuCanvas.VeilOriginals();
		return new PickerRowSkin(menuCanvas, card);
	}

	internal void DrawCard(PickerCard data, bool focus)
	{
		Active = default(Rect);
		Rect box = MenuCanvas.Inset(PickerSkin.Box(_card, new Rect(-170f, -115f, 340f, 230f)), 2f);
		_ = box.width;
		float height = box.height;
		float num = Math.Min(14f, height * 0.06f);
		float num2 = Math.Max(8f, height * 0.045f);
		bool flag = data.Equipped > 0;
		MenuCanvas canvas = _canvas;
		canvas.Begin();
		canvas.Plate(box, num, focus ? MenuLook.Raised : MenuLook.Panel);
		canvas.Frame(box, num, focus ? MenuLook.Line : (flag ? MenuLook.Faded(MenuLook.Amber, 0.8f) : MenuLook.LineDim));
		if (flag)
		{
			canvas.Rect(Rect.MinMaxRect(box.xMin + 2f, box.yMin + num, box.xMin + 6f, box.yMax - num), MenuLook.Amber);
		}
		float num3 = Math.Min(24f, height * 0.1f);
		float num4 = num3 * 0.72f;
		bool flag2 = data.Subtitle.Length > 0;
		float num5 = box.yMin + num2 + (flag2 ? (num4 * 1.5f) : 0f) + num3 * 1.4f;
		Rect box2 = Rect.MinMaxRect(box.xMin + num2 + 4f, num5, box.xMax - num2, box.yMax - num2);
		canvas.Plate(box2, num * 0.7f, MenuLook.Bay);
		Sprite sprite = PickerSkin.Picture(data.Icon);
		if (sprite != null)
		{
			canvas.Icon(sprite, MenuCanvas.Inset(box2, num2 * 0.6f), Color.white);
		}
		else
		{
			Color? swatch = data.Swatch;
			if (swatch.HasValue)
			{
				Color valueOrDefault = swatch.GetValueOrDefault();
				canvas.Plate(MenuCanvas.Inset(box2, num2), num * 0.6f, new Color(valueOrDefault.r, valueOrDefault.g, valueOrDefault.b, 1f));
			}
			else
			{
				canvas.Rect(new Rect(box2.center.x - box2.width * 0.1f, box2.center.y - 1f, box2.width * 0.2f, 2f), MenuLook.LineDim);
			}
		}
		if (flag)
		{
			float num6 = Math.Min(30f, height * 0.13f);
			Rect box3 = new Rect(box2.xMax - num6 - 6f, box2.yMax - num6 - 6f, num6, num6);
			canvas.Plate(box3, num6 * 0.25f, MenuLook.Amber);
			canvas.Picture(UIKitSprites.Tick, MenuCanvas.Inset(box3, num6 * 0.15f), MenuLook.Ink);
		}
		float num7 = box.xMin + num2 + 6f;
		float fit = box.xMax - num2 - num7;
		float num8 = num5 - num3 * 0.8f;
		canvas.Text(data.Title, num7, num8, num3, (focus || flag) ? MenuLook.Line : MenuLook.Text, HudAlign.Left, fit, rich: false, shrink: false);
		if (flag2)
		{
			canvas.Text(data.Subtitle, num7, num8 - num3 * 0.6f - num4 * 0.75f, num4, data.Accent ?? MenuLook.Dim, HudAlign.Left, fit, rich: false, shrink: false);
		}
		canvas.End();
	}

	internal void Draw(PickerCard data, bool focus, float listRight)
	{
		Active = default(Rect);
		Rect box = RowBox(listRight);
		float height = box.height;
		float y = box.center.y;
		float cut = height * 0.12f;
		bool flag = data.Equipped > 0;
		MenuCanvas canvas = _canvas;
		canvas.Begin();
		canvas.Plate(box, cut, focus ? MenuLook.Raised : MenuLook.Panel);
		canvas.Frame(box, cut, focus ? MenuLook.Line : (flag ? MenuLook.LineMid : MenuLook.LineDim));
		canvas.Rect(Rect.MinMaxRect(box.xMin + 2f, box.yMin + height * 0.16f, box.xMin + (focus ? 6f : 4f), box.yMax - height * 0.16f), focus ? MenuLook.Line : MenuLook.Faded(data.Accent ?? MenuLook.LineDim, 0.7f));
		float num = height * 0.07f;
		Rect box2 = Rect.MinMaxRect(box.xMin + num + 6f, box.yMin + num, box.xMin + num + 6f + height * 1.55f, box.yMax - num);
		canvas.Plate(box2, height * 0.08f, MenuLook.Bay);
		Sprite sprite = PickerSkin.Picture(data.Icon);
		if (sprite != null)
		{
			canvas.Icon(sprite, MenuCanvas.Inset(box2, height * 0.05f), Color.white);
		}
		else
		{
			Color? swatch = data.Swatch;
			if (swatch.HasValue)
			{
				Color valueOrDefault = swatch.GetValueOrDefault();
				Rect box3 = MenuCanvas.Inset(box2, height * 0.1f);
				canvas.Plate(box3, height * 0.08f, new Color(valueOrDefault.r, valueOrDefault.g, valueOrDefault.b, 1f));
				canvas.Frame(box3, height * 0.08f, focus ? MenuLook.Line : MenuLook.LineMid);
			}
			else
			{
				canvas.Rect(new Rect(box2.center.x - box2.width * 0.15f, box2.center.y - 1f, box2.width * 0.3f, 2f), MenuLook.LineDim);
			}
		}
		float num2 = box2.xMax + height * 0.2f;
		float num3 = (flag ? (box.xMax - height * 0.95f) : (box.xMax - height * 0.2f));
		bool flag2 = data.Subtitle.Length > 0;
		Color colour = ((focus || flag) ? MenuLook.Line : MenuLook.Text);
		if (canvas.TextWidth(data.Title, height * 0.3f) * 0.6f > num3 - num2)
		{
			canvas.Paragraph(data.Title, Rect.MinMaxRect(num2, flag2 ? (y - height * 0.1f) : (box.yMin + num), num3, box.yMax - num), height * 0.22f, colour);
		}
		else
		{
			canvas.Text(data.Title, num2, flag2 ? (y + height * 0.13f) : y, height * 0.3f, colour, HudAlign.Left, num3 - num2);
		}
		if (flag2)
		{
			float num4 = height * 0.085f;
			Color colour2 = data.Accent ?? MenuLook.Dim;
			float num5 = y - height * 0.22f;
			canvas.Rect(new Rect(num2, num5 - num4 / 2f, num4, num4), colour2);
			canvas.Text(data.Subtitle, num2 + num4 * 1.8f, num5, height * 0.17f, data.Accent ?? MenuLook.Dim, HudAlign.Left, num3 - num2 - num4 * 1.8f);
		}
		if (flag)
		{
			Rect box4 = new Rect(box.xMax - height * 0.85f, y - height * 0.22f, height * 0.66f, height * 0.44f);
			canvas.Plate(box4, height * 0.1f, MenuLook.Amber);
			canvas.Text(MenuLook.Number(data.Equipped), box4.center.x, box4.center.y, height * 0.3f, MenuLook.Ink, HudAlign.Centre);
		}
		canvas.End();
	}
}
