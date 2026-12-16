using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class HudTable
{
	private readonly record struct Row(TableCell[]? Cells, string Section, Color SectionColour);

	private string[] _heads = Array.Empty<string>();

	private Color[] _headColours = Array.Empty<Color>();

	private Color?[] _underlines = Array.Empty<Color?>();

	private HudAlign[] _aligns = Array.Empty<HudAlign>();

	private float[] _widths = Array.Empty<float>();

	private float[] _wants = Array.Empty<float>();

	private readonly List<Row> _rows = new List<Row>();

	private bool _dirty = true;

	private float _laidWidth = -1f;

	private float _laidHeight = -1f;

	private float _laidMin;

	public float Px { get; set; } = 17f;

	public float HeadPx { get; set; } = 16f;

	public float RowHeight { get; set; } = 32f;

	public float HeadHeight { get; set; } = 38f;

	public float ColumnGap { get; set; } = 28f;

	public float Pad { get; set; } = 16f;

	public Color Stripe { get; set; } = new Color(1f, 1f, 1f, 0.02f);

	public Color Rule { get; set; } = new Color(1f, 1f, 1f, 0.3f);

	public float Width { get; private set; }

	public float Height { get; private set; }

	public float FullHeight => HeadHeight + (float)_rows.Count * RowHeight;

	public int Shown { get; private set; }

	public int Count => _rows.Count;

	public int First { get; set; }

	public void Scroll(int rows)
	{
		First += rows;
	}

	public void Clear()
	{
		_rows.Clear();
		_dirty = true;
	}

	public void SetColumns(string[] heads, Color headColour, HudAlign first = HudAlign.Left, HudAlign rest = HudAlign.Right)
	{
		_heads = heads;
		_headColours = new Color[heads.Length];
		_underlines = new Color?[heads.Length];
		_aligns = new HudAlign[heads.Length];
		_widths = new float[heads.Length];
		_wants = new float[heads.Length];
		for (int i = 0; i < heads.Length; i++)
		{
			_headColours[i] = headColour;
			_aligns[i] = ((i == 0) ? first : rest);
		}
		_dirty = true;
	}

	public void SetHead(int column, Color colour, Color? underline = null)
	{
		_headColours[column] = colour;
		_underlines[column] = underline;
	}

	public void SetAlign(int column, HudAlign align)
	{
		_aligns[column] = align;
	}

	public void AddRow(params TableCell[] cells)
	{
		_rows.Add(new Row(cells, "", default(Color)));
		_dirty = true;
	}

	public void AddSection(string title, Color colour)
	{
		_rows.Add(new Row(null, title, colour));
		_dirty = true;
	}

	public void Layout(HudCanvas c, float maxWidth, float maxHeight, float minWidth = 0f)
	{
		if (!_dirty && maxWidth == _laidWidth && maxHeight == _laidHeight && minWidth == _laidMin)
		{
			return;
		}
		_dirty = false;
		_laidWidth = maxWidth;
		_laidHeight = maxHeight;
		_laidMin = minWidth;
		int num = _heads.Length;
		float num2 = 0f;
		for (int i = 0; i < num; i++)
		{
			_wants[i] = ((HeadHeight > 0f) ? c.TextWidth(_heads[i], HeadPx, bold: true) : 0f);
		}
		foreach (Row row in _rows)
		{
			if (row.Cells == null)
			{
				num2 = Math.Max(num2, c.TextWidth(row.Section, HeadPx, bold: true));
				continue;
			}
			for (int j = 0; j < num && j < row.Cells.Length; j++)
			{
				_wants[j] = Math.Max(_wants[j], c.TextWidth(row.Cells[j].Text, Px, row.Cells[j].Bold));
			}
		}
		float num3 = 2f * Pad + (float)Math.Max(0, num - 1) * ColumnGap;
		ColumnFit.Widths(_wants, maxWidth - num3, _widths);
		float num4 = num3;
		float[] widths = _widths;
		foreach (float num5 in widths)
		{
			num4 += num5;
		}
		if (num > 0 && num4 < minWidth)
		{
			_widths[0] += minWidth - num4;
			num4 = minWidth;
		}
		if (num > 0 && num4 < num2 + 2f * Pad)
		{
			_widths[0] += num2 + 2f * Pad - num4;
			num4 = num2 + 2f * Pad;
		}
		Width = num4;
		Shown = Math.Clamp((int)((maxHeight - HeadHeight) / RowHeight), 0, _rows.Count);
		Height = HeadHeight + (float)Shown * RowHeight;
	}

	public void Draw(HudCanvas c, float left, float top)
	{
		First = Math.Clamp(First, 0, Math.Max(0, _rows.Count - Shown));
		float y = top - HeadHeight / 2f;
		float num = left + Pad;
		for (int i = 0; i < _heads.Length; i++)
		{
			if (!(HeadHeight > 0f))
			{
				break;
			}
			float x = Across(num, _widths[i], _aligns[i]);
			c.Text(c.FitText(_heads[i], HeadPx, bold: true, _widths[i]), x, y, HeadPx, _headColours[i], _aligns[i], bold: true);
			Color? color = _underlines[i];
			if (color.HasValue)
			{
				Color valueOrDefault = color.GetValueOrDefault();
				c.Rect(num + _widths[i] / 2f, top - HeadHeight + 3f, _widths[i], 3f, valueOrDefault);
			}
			num += _widths[i] + ColumnGap;
		}
		if (HeadHeight > 0f)
		{
			c.Rect(left + Width / 2f, top - HeadHeight, Width - 2f * Pad, 1.5f, Rule);
		}
		y = top - HeadHeight - RowHeight / 2f;
		int num2 = 0;
		int num3 = First;
		while (num3 < First + Shown && num3 < _rows.Count)
		{
			Row row = _rows[num3];
			if (row.Cells == null)
			{
				c.Text(c.FitText(row.Section, HeadPx, bold: true, Width - 2f * Pad), left + Pad, y - 2f, HeadPx, row.SectionColour, HudAlign.Left, bold: true);
				c.Rect(left + Width / 2f, y - RowHeight / 2f + 2f, Width - 2f * Pad, 1f, row.SectionColour * new Color(1f, 1f, 1f, 0.35f));
				num2 = 0;
			}
			else
			{
				if (num2++ % 2 == 0 && Stripe.a > 0f)
				{
					c.Rect(left + Width / 2f, y, Width - 2f * Pad + 8f, RowHeight - 2f, Stripe);
				}
				num = left + Pad;
				for (int j = 0; j < _heads.Length; j++)
				{
					if (j < row.Cells.Length)
					{
						string text = row.Cells[j].Text;
						if (text != null && text.Length > 0)
						{
							TableCell tableCell = row.Cells[j];
							c.Text(c.FitText(text, Px, tableCell.Bold, _widths[j]), Across(num, _widths[j], _aligns[j]), y, Px, tableCell.Colour, _aligns[j], tableCell.Bold);
						}
					}
					num += _widths[j] + ColumnGap;
				}
			}
			num3++;
			y -= RowHeight;
		}
		ScrollThumb(c, left + Width - 5f, top - HeadHeight, (float)Shown * RowHeight, First, Shown, _rows.Count, Rule);
	}

	public static void ScrollThumb(HudCanvas c, float x, float top, float height, int first, int shown, int count, Color colour)
	{
		if (count > shown && count > 0 && !(height <= 0f))
		{
			float num = Math.Max(16f, height * (float)shown / (float)count);
			float y = top - num / 2f - (height - num) * (float)first / (float)Math.Max(1, count - shown);
			c.Rect(x, y, 4f, num, colour);
		}
	}

	private static float Across(float x, float width, HudAlign align)
	{
		return align switch
		{
			HudAlign.Centre => x + width / 2f,
			HudAlign.Left => x,
			_ => x + width,
		};
	}
}
