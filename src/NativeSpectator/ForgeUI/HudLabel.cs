using System;
using UnityEngine;

namespace ForgeUI;

public sealed class HudLabel : HudWidget
{
	private readonly Func<string>[] _lines;

	private readonly string[] _read;

	private HudCanvas? _canvas;

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public Color Colour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.85f);

	public float Px { get; set; } = 16f;

	public float LineStep { get; set; } = 21f;

	public HudAlign Align { get; set; }

	public bool Inline { get; set; }

	public float Gap { get; set; } = 28f;

	internal HudLabel(Func<string>[] lines)
	{
		_lines = lines;
		_read = new string[lines.Length];
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
	}

	private void Read()
	{
		for (int i = 0; i < _lines.Length; i++)
		{
			try
			{
				_read[i] = _lines[i]() ?? "";
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-label-line-failed", "Label '" + base.Id + "' line " + i + " failed: " + ex);
				_lines[i] = () => "";
				_read[i] = "";
			}
		}
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		float unit = _canvas.Unit;
		float num = LineStep * unit;
		float width = hud.Slot.Width;
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		int item2 = tuple.Y;
		float num2 = ScreenMath.Span(item, width);
		Read();
		if (Inline)
		{
			float num3 = Gap * unit;
			float num4 = 0f;
			int num5 = 0;
			for (int i = 0; i < _read.Length; i++)
			{
				if (_read[i].Length > 0)
				{
					num4 += ((num5++ > 0) ? num3 : 0f) + _canvas.TextWidth(_read[i], Px);
				}
			}
			float y = ScreenMath.Span(item2, num) + num / 2f;
			float num6 = ((Align == HudAlign.Right) ? (num2 + width - num4) : ((Align == HudAlign.Centre) ? (num2 + (width - num4) / 2f) : num2));
			bool flag = true;
			for (int j = 0; j < _read.Length; j++)
			{
				if (_read[j].Length != 0)
				{
					if (!flag)
					{
						_canvas.Rect(num6 - num3 / 2f, y, unit, Px * 0.75f * unit, UIKitColors.Faded(Colour, 0.4f));
					}
					flag = false;
					num6 += _canvas.Text(_read[j], num6, y, Px, Colour) + num3;
				}
			}
			_canvas.End();
			return;
		}
		float num7 = (float)_lines.Length * num;
		float x = ((Align == HudAlign.Right) ? (num2 + width) : ((Align == HudAlign.Centre) ? (num2 + width / 2f) : num2));
		float num8 = ScreenMath.Span(item2, num7) + num7 - num / 2f;
		int num9 = 0;
		while (num9 < _read.Length)
		{
			if (_read[num9].Length > 0)
			{
				_canvas.Text(_read[num9], x, num8, Px, Colour, Align);
			}
			num9++;
			num8 -= num;
		}
		_canvas.End();
	}
}
