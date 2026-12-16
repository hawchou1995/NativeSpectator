using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class HudKeyGuide
{
	private sealed class LaidGroup
	{
		internal string Title = "";

		internal readonly List<KeyGuideRow> Rows = new List<KeyGuideRow>();

		internal readonly List<List<string>> Lines = new List<List<string>>();

		internal float Height;

		internal float Keys;

		internal float Text;

		internal int Column;
	}

	private const float Px = 17f;

	private const float TitlePx = 17f;

	private const float CapPx = 16f;

	private const float Row = 40f;

	private const float Line = 26f;

	private const float Title = 46f;

	private const float CapHeight = 32f;

	private const float CapPad = 20f;

	private const float CapGap = 6f;

	private const float GroupGap = 22f;

	private const float ColumnGap = 56f;

	private const float KeyGap = 20f;

	private const float TextMax = 520f;

	private IReadOnlyList<KeyGuideGroup> _groups = Array.Empty<KeyGuideGroup>();

	private readonly List<LaidGroup> _laid = new List<LaidGroup>();

	private readonly List<(float Keys, float Text)> _columns = new List<(float, float)>();

	private bool _dirty = true;

	private float _laidWidth = -1f;

	private float _laidHeight = -1f;

	public float Width { get; private set; }

	public float Height { get; private set; }

	public void Set(IReadOnlyList<KeyGuideGroup> groups)
	{
		_groups = groups;
		_dirty = true;
	}

	public void Layout(HudCanvas c, float maxWidth, float maxHeight)
	{
		if (!_dirty && maxWidth == _laidWidth && maxHeight == _laidHeight)
		{
			return;
		}
		_dirty = false;
		_laidWidth = maxWidth;
		_laidHeight = maxHeight;
		_laid.Clear();
		float num = 0f;
		float num2 = 0f;
		foreach (KeyGuideGroup group in _groups)
		{
			LaidGroup laidGroup = new LaidGroup
			{
				Title = group.Title,
				Height = 46f
			};
			KeyGuideRow[] rows = group.Rows;
			for (int i = 0; i < rows.Length; i++)
			{
				KeyGuideRow item = rows[i];
				List<string> list = new List<string>();
				c.Wrap(item.Text, 17f, bold: false, 520f, list);
				laidGroup.Rows.Add(item);
				laidGroup.Lines.Add(list);
				laidGroup.Height += RowHeight(list.Count);
				laidGroup.Keys = Math.Max(laidGroup.Keys, CapsWidth(c, item.Keys));
				foreach (string item4 in list)
				{
					laidGroup.Text = Math.Max(laidGroup.Text, c.TextWidth(item4, 17f));
				}
			}
			_laid.Add(laidGroup);
			num = Math.Max(num, laidGroup.Keys);
			num2 = Math.Max(num2, laidGroup.Text);
		}
		float val = num + 20f + num2 + 56f;
		int maxColumns = Math.Max(1, (int)((maxWidth + 56f) / Math.Max(1f, val)));
		float[] array = new float[_laid.Count];
		for (int j = 0; j < array.Length; j++)
		{
			array[j] = _laid[j].Height;
		}
		float height;
		int[] array2 = KeyGuideLayout.Columns(array, 22f, maxHeight, maxColumns, out height);
		_columns.Clear();
		for (int k = 0; k < _laid.Count; k++)
		{
			_laid[k].Column = array2[k];
			while (_columns.Count <= array2[k])
			{
				_columns.Add((0f, 0f));
			}
			var (val2, val3) = _columns[array2[k]];
			_columns[array2[k]] = (Math.Max(val2, _laid[k].Keys), Math.Max(val3, _laid[k].Text));
		}
		float num3 = 0f;
		foreach (var column in _columns)
		{
			float item2 = column.Keys;
			float item3 = column.Text;
			num3 += item2 + 20f + item3;
		}
		Width = num3 + (float)Math.Max(0, _columns.Count - 1) * 56f;
		Height = height;
	}

	public void Draw(HudCanvas c, float left, float top, Color titleColour, Color text, Color capText, Color capFill, Color capLine)
	{
		float num = left;
		for (int i = 0; i < _columns.Count; i++)
		{
			float num2 = top;
			var (num3, num4) = _columns[i];
			foreach (LaidGroup item in _laid)
			{
				if (item.Column != i)
				{
					continue;
				}
				c.Text(item.Title, num, num2 - 23f + 2f, 17f, titleColour, HudAlign.Left, bold: true);
				c.Rect(num + (num3 + 20f + num4) / 2f, num2 - 46f + 6f, num3 + 20f + num4, 1.5f, titleColour * new Color(1f, 1f, 1f, 0.45f));
				num2 -= 46f;
				for (int j = 0; j < item.Rows.Count; j++)
				{
					List<string> list = item.Lines[j];
					float num5 = RowHeight(list.Count);
					float num6 = num2 - 20f;
					float num7 = num;
					string[] keys = item.Rows[j].Keys;
					foreach (string key in keys)
					{
						num7 += Cap(c, key, num7, num6, capText, capFill, capLine) + 6f;
					}
					for (int l = 0; l < list.Count; l++)
					{
						c.Text(list[l], num + num3 + 20f, num6 - (float)l * 26f, 17f, text);
					}
					num2 -= num5;
				}
				num2 -= 22f;
			}
			num += num3 + 20f + num4 + 56f;
		}
	}

	private static float RowHeight(int lines)
	{
		return 40f + (float)Math.Max(0, lines - 1) * 26f;
	}

	private static float CapsWidth(HudCanvas c, string[] keys)
	{
		float num = 0f;
		foreach (string text in keys)
		{
			num += c.TextWidth(text, 16f, bold: true) + 20f + 6f;
		}
		return Math.Max(0f, num - 6f);
	}

	private static float Cap(HudCanvas c, string key, float left, float y, Color ink, Color fill, Color line)
	{
		float num = c.TextWidth(key, 16f, bold: true) + 20f;
		c.Plate(left + num / 2f, y, num, 32f, 8f, fill);
		c.Frame(left + num / 2f, y, num, 32f, 8f, line);
		c.Text(key, left + num / 2f, y, 16f, ink, HudAlign.Centre, bold: true);
		return num;
	}
}
