using System;
using System.Collections.Generic;
using System.Text;
using CellMenu;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class PickerDetailSkin
{
	private const int MaxBadges = 12;

	private const int MaxReadouts = 4;

	private readonly MenuCanvas _canvas;

	private readonly MenuCanvas _rows;

	private readonly Rect _box;

	private readonly StringBuilder _body = new StringBuilder();

	private const float SchemeWidth = 0.22f;

	private float _rowsX;

	private float _rowsWidth;

	private float _rowHeight;

	private float _schemeRowsTop;

	private float _rowsTop;

	private int _rowsFirst;

	private int _rowsRoom;

	private PickerDetailSkin(MenuCanvas canvas, MenuCanvas rows, Rect box)
	{
		_canvas = canvas;
		_rows = rows;
		_box = box;
	}

	internal static PickerDetailSkin? On(CM_ScrollWindowInfoBox box)
	{
		SpriteRenderer spriteRenderer = box.m_infoMainIcon ?? box.GetComponentInChildren<SpriteRenderer>(includeInactive: true);
		TextMeshPro textMeshPro = box.m_infoDescriptionText ?? box.m_infoMainTitleText;
		if (spriteRenderer == null || textMeshPro == null)
		{
			Plugin.Error("ui-pickers-details-box-has-no-sprite", "The picker's details box has no sprite or text to draw with; it shows the game's box.");
			return null;
		}
		Rect box2 = MenuCanvas.BoxIn(box.transform, box.m_collider, new Rect(-300f, -350f, 600f, 700f));
		int num = MenuCanvas.TopOrder(box) + 1;
		return new PickerDetailSkin(new MenuCanvas(box.transform, "ForgeUI.Details", spriteRenderer, textMeshPro, num), new MenuCanvas(box.transform, "ForgeUI.DetailRows", spriteRenderer, textMeshPro, num + 1000), box2);
	}

	internal void Destroy()
	{
		_canvas.Destroy();
		_rows.Destroy();
	}

	internal void Draw(PickerInfo info, string? warning)
	{
		Draw(info, warning, null, default(PickerPanelView), null);
	}

	internal void Draw(PickerInfo info, string? warning, PickerPanel? panel, PickerPanelView view, List<PickerHit>? hits)
	{
		hits?.Clear();
		MenuCanvas canvas = _canvas;
		Rect box = _box;
		float width = box.width;
		float height = box.height;
		float num = Math.Max(12f, width * 0.04f);
		float num2 = box.xMin + num;
		float num3 = width - 2f * num;
		canvas.Begin();
		canvas.Plate(box, 0f, MenuLook.Ink);
		if (panel != null && hits != null)
		{
			DrawPanel(info, warning, panel, view, hits, num2, num3, num);
			canvas.End();
			return;
		}
		_rows.Clear();
		Rect hero = new Rect(num2, box.yMax - num - height * 0.4f, num3, height * 0.4f);
		Hero(info, hero, height);
		float num4 = hero.yMin - height * 0.045f;
		if (info.Subtitle.Length > 0)
		{
			float num5 = height * 0.02f;
			Color colour = info.Accent ?? MenuLook.Dim;
			canvas.Rect(new Rect(num2, num4 - num5 / 2f, num5, num5), colour);
			canvas.Text(info.Subtitle, num2 + num5 * 1.7f, num4, height * 0.03f, colour, HudAlign.Left, num3 - num5 * 1.7f);
		}
		num4 -= height * 0.065f;
		if (canvas.TextWidth(info.Title, height * 0.065f) * 0.6f > num3)
		{
			canvas.Paragraph(info.Title, Rect.MinMaxRect(num2, num4 - height * 0.05f, num2 + num3, num4 + height * 0.035f), height * 0.04f, MenuLook.Line);
		}
		else
		{
			canvas.Text(info.Title, num2, num4, height * 0.065f, MenuLook.Line, HudAlign.Left, num3);
		}
		num4 -= height * 0.07f;
		int num6 = Math.Min(info.Badges.Count, 12);
		if (num6 > 0)
		{
			float num7 = height * 0.056f;
			float num8 = num7 * 0.2f;
			for (int i = 0; i < num6; i++)
			{
				Rect box2 = new Rect(num2 + (float)i * (num7 + num8), num4 - num7 / 2f, num7, num7);
				canvas.Plate(box2, num7 * 0.22f, MenuLook.Raised);
				canvas.Frame(box2, num7 * 0.22f, MenuLook.Line);
				Sprite sprite = info.Badges[i];
				if (sprite != null)
				{
					canvas.Picture(sprite, MenuCanvas.Inset(box2, num7 * 0.24f), MenuLook.Line);
				}
			}
			num4 -= num7 / 2f + height * 0.035f;
		}
		else
		{
			num4 += height * 0.02f;
		}
		int num9 = Math.Min(info.Readouts.Count, 4);
		float num10 = height * 0.15f;
		float num11 = ((num9 > 0) ? (box.yMin + num + num10 + height * 0.03f) : (box.yMin + num));
		canvas.Rect(new Rect(num2, num4 + height * 0.012f, num3, 1.5f), MenuLook.LineDim);
		_body.Clear();
		if (!string.IsNullOrEmpty(warning))
		{
			_body.Append("<color=#FF6B6B>").Append(RichText.Plain(warning)).Append("</color>\n\n");
		}
		Stats(_body, info.Stats);
		_body.Append(info.Body);
		if (_body.Length > 0 && num4 > num11)
		{
			canvas.Paragraph(_body.ToString(), Rect.MinMaxRect(num2, num11, num2 + num3, num4), height * 0.027f, MenuLook.Body, rich: true);
		}
		if (num9 > 0)
		{
			float num12 = width * 0.02f;
			float num13 = (num3 - num12 * (float)(num9 - 1)) / (float)num9;
			for (int j = 0; j < num9; j++)
			{
				PickerReadout readout = info.Readouts[j];
				Readout(canvas, in readout, new Rect(num2 + (float)j * (num13 + num12), box.yMin + num, num13, num10));
			}
		}
		canvas.End();
	}

	private void Hero(PickerInfo info, Rect hero, float H)
	{
		MenuCanvas canvas = _canvas;
		canvas.Plate(hero, 14f, MenuLook.Bay);
		Color? accent = info.Accent;
		if (accent.HasValue)
		{
			Color valueOrDefault = accent.GetValueOrDefault();
			if (!info.Swatch.HasValue)
			{
				float num = Math.Min(hero.width, hero.height) * 1.05f;
				canvas.Picture(UIKitSprites.GlowBlob, new Rect(hero.center.x - num / 2f, hero.center.y - num / 2f, num, num), MenuLook.Faded(valueOrDefault, 0.3f));
			}
		}
		Sprite sprite = PickerSkin.Picture(info.Icon);
		Rect rect = MenuCanvas.Inset(hero, H * 0.035f);
		accent = info.Swatch;
		if (accent.HasValue)
		{
			Color valueOrDefault2 = accent.GetValueOrDefault();
			Color colour = new Color(valueOrDefault2.r, valueOrDefault2.g, valueOrDefault2.b, 1f);
			Rect box = ((sprite == null) ? rect : Rect.MinMaxRect(rect.xMin, rect.yMin, rect.xMax, rect.yMin + rect.height * 0.22f));
			canvas.Plate(box, 12f, colour);
			canvas.Frame(box, 12f, MenuLook.LineMid);
			if (sprite != null)
			{
				rect = Rect.MinMaxRect(rect.xMin, box.yMax + H * 0.01f, rect.xMax, rect.yMax);
			}
		}
		if (sprite != null)
		{
			canvas.Icon(sprite, rect, Color.white);
		}
		Brackets(canvas, MenuCanvas.Inset(hero, 8f));
	}

	private void DrawPanel(PickerInfo info, string? warning, PickerPanel panel, PickerPanelView view, List<PickerHit> hits, float x, float inner, float p)
	{
		MenuCanvas canvas = _canvas;
		Rect box = _box;
		float height = box.height;
		float num = box.yMax - p;
		if (info.Icon != null || info.Swatch.HasValue)
		{
			Rect hero = new Rect(x, num - height * 0.34f, inner, height * 0.34f);
			Hero(info, hero, height);
			num = hero.yMin;
		}
		num -= height * 0.04f;
		float num2 = height * 0.048f;
		canvas.Text(info.Title, x, num - num2 * 0.2f, num2, MenuLook.Line, HudAlign.Left, inner, rich: false, shrink: false);
		num -= num2 * 1.05f;
		if (info.Subtitle.Length > 0)
		{
			float num3 = height * 0.026f;
			canvas.Text(info.Subtitle, x, num, num3, info.Accent ?? MenuLook.Dim, HudAlign.Left, inner, rich: false, shrink: false);
			num -= num3 * 1.6f;
		}
		num -= height * 0.012f;
		float num4 = height * 0.024f;
		float num5 = height * 0.075f * panel.RowScale;
		int count = panel.Schemes.Count;
		float num6 = box.yMin + p;
		float rowHeight = num5;
		_rowsX = x;
		_rowsWidth = inner;
		_rowHeight = rowHeight;
		_rowsRoom = 0;
		if (count > 0)
		{
			float num7 = inner * 0.025f;
			int num8 = Math.Max(1, (int)((inner + num7) / (height * 0.22f + num7)));
			int num9 = (count + num8 - 1) / num8;
			int num10 = Math.Clamp(view.SchemePage, 0, num9 - 1);
			Heading(panel.SchemesTitle, x, inner, num, num4, num10, num9, PickerHitKind.SchemePage, hits);
			num -= num4 * 1.6f;
			float num11 = height * 0.13f;
			float num12 = (inner - num7 * (float)(num8 - 1)) / (float)num8;
			for (int i = 0; i < num8; i++)
			{
				int num13 = num10 * num8 + i;
				if (num13 >= count)
				{
					break;
				}
				Rect rect = new Rect(x + (float)i * (num12 + num7), num - num11, num12, num11);
				Scheme(panel.Schemes[num13], rect);
				hits.Add(new PickerHit(rect, rect, PickerHitKind.Scheme, num13));
			}
			num = (_schemeRowsTop = num - (num11 + height * 0.015f)) - num5 * (float)panel.SchemeControlCount;
			num -= height * 0.025f;
		}
		int count2 = panel.Controls.Count;
		if (count2 > 0)
		{
			int num14 = Math.Max(1, (int)((num - num4 * 1.6f - num6) / num5));
			int num15 = (count2 + num14 - 1) / num14;
			int num16 = Math.Clamp(view.ControlPage, 0, num15 - 1);
			Heading(panel.ControlsTitle, x, inner, num, num4, num16, num15, PickerHitKind.ControlPage, hits);
			num = (_rowsTop = num - num4 * 1.6f);
			_rowsFirst = num16 * num14;
			_rowsRoom = num14;
			num -= num5 * (float)Math.Min(num14, count2 - _rowsFirst) + height * 0.02f;
		}
		if (panel.ControlCount > 0)
		{
			DrawControls(panel, view, hits);
		}
		else
		{
			_rows.Clear();
		}
		_body.Clear();
		if (!string.IsNullOrEmpty(warning))
		{
			_body.Append("<color=#FF6B6B>").Append(RichText.Plain(warning)).Append("</color>\n\n");
		}
		_body.Append(info.Body);
		if (_body.Length > 0 && num - num6 > height * 0.04f)
		{
			canvas.Paragraph(_body.ToString(), Rect.MinMaxRect(x, num6, x + inner, num), height * 0.027f, MenuLook.Body, rich: true);
		}
	}

	internal void DrawControls(PickerPanel panel, PickerPanelView view, List<PickerHit>? hits = null)
	{
		MenuCanvas rows = _rows;
		float rowHeight = _rowHeight;
		int schemeControlCount = panel.SchemeControlCount;
		int num = schemeControlCount + Math.Max(0, Math.Min(_rowsRoom, panel.Controls.Count - _rowsFirst));
		rows.Begin();
		for (int i = 0; i < num; i++)
		{
			int num2 = ((i < schemeControlCount) ? i : (schemeControlCount + _rowsFirst + (i - schemeControlCount)));
			float num3 = ((i < schemeControlCount) ? (_schemeRowsTop - (float)i * rowHeight) : (_rowsTop - (float)(i - schemeControlCount) * rowHeight));
			Rect rect = new Rect(_rowsX, num3 - rowHeight, _rowsWidth, rowHeight - 4f);
			Rect active = MenuControlLook.Row(rows, rect, panel.Control(num2), num2 == view.Focus, num2 == view.Drag);
			hits?.Add(new PickerHit(rect, active, PickerHitKind.Control, num2));
		}
		rows.End();
	}

	private void Heading(string title, float x, float inner, float y, float size, int page, int pages, PickerHitKind arrows, List<PickerHit> hits)
	{
		MenuCanvas canvas = _canvas;
		float num = x + inner;
		if (pages > 1)
		{
			float num2 = size * 1.5f;
			Rect rect = new Rect(num - num2, y - num2 / 2f, num2, num2);
			Rect rect2 = new Rect(rect.xMin - num2 * 4f, rect.yMin, num2, num2);
			Arrow(rect2, ArrowDirection.Left, page > 0);
			Arrow(rect, ArrowDirection.Right, page < pages - 1);
			canvas.Text(MenuLook.Number(page + 1) + "/" + MenuLook.Number(pages), (rect2.xMax + rect.xMin) / 2f, y, size * 0.85f, MenuLook.Dim, HudAlign.Centre);
			if (page > 0)
			{
				hits.Add(new PickerHit(rect2, rect2, arrows, -1));
			}
			if (page < pages - 1)
			{
				hits.Add(new PickerHit(rect, rect, arrows, 1));
			}
			num = rect2.xMin - size;
		}
		canvas.Text(title, x, y, size, MenuLook.Dim, HudAlign.Left, num - x, rich: false, shrink: false);
		canvas.Rect(new Rect(x, y - size * 0.85f, inner, 1.5f), MenuLook.LineDim);
	}

	private void Arrow(Rect box, ArrowDirection direction, bool on)
	{
		_canvas.Plate(box, box.height * 0.2f, on ? MenuLook.Raised : MenuLook.Ink);
		_canvas.Frame(box, box.height * 0.2f, on ? MenuLook.LineMid : MenuLook.LineFaint);
		_canvas.Picture(UIKitSprites.Arrow(direction), MenuCanvas.Inset(box, box.height * 0.28f), on ? MenuLook.Line : MenuLook.LineDim);
	}

	private void Scheme(PickerScheme scheme, Rect r)
	{
		MenuCanvas canvas = _canvas;
		float height = r.height;
		float cut = height * 0.1f;
		canvas.Plate(r, cut, scheme.Chosen ? MenuLook.Raised : MenuLook.Panel);
		canvas.Frame(r, cut, scheme.Chosen ? MenuLook.Amber : MenuLook.LineDim);
		Rect box = Rect.MinMaxRect(r.xMin + height * 0.08f, r.yMin + height * 0.5f, r.xMax - height * 0.08f, r.yMax - height * 0.09f);
		int num = Math.Min(scheme.Colours.Count, 8);
		if (num > 0)
		{
			float num2 = box.width / (float)num;
			for (int i = 0; i < num; i++)
			{
				Color color = scheme.Colours[i];
				canvas.Rect(new Rect(box.xMin + (float)i * num2, box.yMin, num2, box.height), new Color(color.r, color.g, color.b, 1f));
			}
		}
		else
		{
			canvas.Rect(new Rect(box.center.x - box.width * 0.15f, box.center.y - 1f, box.width * 0.3f, 2f), MenuLook.LineDim);
		}
		canvas.Frame(box, 2f, MenuLook.LineFaint);
		if (scheme.Chosen)
		{
			float num3 = box.height * 0.7f;
			Rect box2 = new Rect(box.xMax - num3 - 3f, box.yMax - num3 - 3f, num3, num3);
			canvas.Plate(box2, num3 * 0.25f, MenuLook.Amber);
			canvas.Picture(UIKitSprites.Tick, MenuCanvas.Inset(box2, num3 * 0.15f), MenuLook.Ink);
		}
		canvas.Paragraph(scheme.Name, Rect.MinMaxRect(r.xMin + height * 0.08f, r.yMin + height * 0.05f, r.xMax - height * 0.08f, box.yMin - height * 0.04f), height * 0.16f, scheme.Chosen ? MenuLook.Line : MenuLook.Text);
	}

	private static void Brackets(MenuCanvas c, Rect r)
	{
		Color colour = MenuLook.Faded(MenuLook.Line, 0.8f);
		c.Rect(new Rect(r.xMin, r.yMax - 2f, 16f, 2f), colour);
		c.Rect(new Rect(r.xMin, r.yMax - 16f, 2f, 16f), colour);
		c.Rect(new Rect(r.xMax - 16f, r.yMax - 2f, 16f, 2f), colour);
		c.Rect(new Rect(r.xMax - 2f, r.yMax - 16f, 2f, 16f), colour);
		c.Rect(new Rect(r.xMin, r.yMin, 16f, 2f), colour);
		c.Rect(new Rect(r.xMin, r.yMin, 2f, 16f), colour);
		c.Rect(new Rect(r.xMax - 16f, r.yMin, 16f, 2f), colour);
		c.Rect(new Rect(r.xMax - 2f, r.yMin, 2f, 16f), colour);
	}

	private static void Readout(MenuCanvas c, in PickerReadout readout, Rect r)
	{
		float height = r.height;
		float num = Math.Min(14f, r.width * 0.08f);
		c.Plate(r, 10f, MenuLook.Panel);
		c.Frame(r, 10f, MenuLook.LineDim);
		c.Text(readout.Label, r.xMin + num, r.yMax - height * 0.2f, height * 0.15f, MenuLook.Dim, HudAlign.Left, r.width - 2f * num);
		if (readout.Endless)
		{
			c.Picture(UIKitSprites.Infinity, new Rect(r.xMin + num, r.yMin + height * 0.3f, height * 0.56f, height * 0.28f), MenuLook.Line);
		}
		else
		{
			c.Quantity(readout.Value, readout.Unit, r.xMin + num, r.yMin + height * 0.46f, height * 0.44f, MenuLook.Line, MenuLook.Dim, r.width - 2f * num);
		}
		Rect box = new Rect(r.xMin + num, r.yMin + height * 0.12f, r.width - 2f * num, 4f);
		c.Rect(box, MenuLook.LineFaint);
		if (readout.Fill > 0f)
		{
			c.Rect(new Rect(box.xMin, box.yMin, box.width * readout.Fill, box.height), MenuLook.Amber);
		}
	}

	private static void Stats(StringBuilder text, IReadOnlyList<PickerStat> stats)
	{
		if (stats == null || stats.Count == 0)
		{
			return;
		}
		foreach (PickerStat stat in stats)
		{
			text.Append(RichText.Plain(stat.Label)).Append("<pos=45%><mspace=0.55em><color=#F2A33A>").Append('|', stat.Value)
				.Append("</color><color=#FFFFFF40>")
				.Append('|', stat.Max - stat.Value)
				.Append("</color></mspace>\n");
		}
		text.Append('\n');
	}
}
