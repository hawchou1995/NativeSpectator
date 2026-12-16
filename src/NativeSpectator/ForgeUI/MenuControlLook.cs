using System;
using UnityEngine;

namespace ForgeUI;

internal static class MenuControlLook
{
	internal static Rect Row(MenuCanvas c, Rect r, UIControl control, bool focus, bool held)
	{
		float num = r.XMin();
		float num2 = r.XMax();
		float num3 = r.YMin();
		float num4 = r.YMax();
		float num5 = num4 - num3;
		bool flag = focus || held;
		c.Plate(r, num5 * 0.12f, flag ? MenuLook.Raised : MenuLook.Panel);
		c.Frame(r, num5 * 0.12f, flag ? MenuLook.Line : MenuLook.LineDim);
		c.Rect(Rect.MinMaxRect(num + 2f, num3 + num5 * 0.16f, num + (focus ? 6f : 4f), num4 - num5 * 0.16f), flag ? MenuLook.Amber : MenuLook.LineDim);
		Rect r2 = Rect.MinMaxRect(num + 10f, num3, num2 - 4f, num4);
		if (!(control is UISlider slider))
		{
			if (!(control is UIToggle toggle))
			{
				if (control is UIPick pick)
				{
					return Pick(c, r2, pick, focus);
				}
				return default(Rect);
			}
			return Toggle(c, r2, toggle, focus);
		}
		return Slider(c, r2, slider, focus, held);
	}

	internal static Rect Slider(MenuCanvas c, Rect r, UISlider slider, bool focus, bool held)
	{
		float num = r.XMin();
		float num2 = r.XMax();
		float num3 = r.YMin();
		float num4 = r.YMax();
		float num5 = num4 - num3;
		float value = slider.Value;
		float num6 = SliderMath.Fraction(value, slider.Min, slider.Max);
		float num7 = num5 * 0.22f;
		float y = num4 - num5 * 0.32f;
		string text = slider.Text(value);
		float num8 = c.TextWidth(text, num5 * 0.26f);
		c.Text(slider.Label, num + num7, y, num5 * 0.26f, focus ? MenuLook.Line : MenuLook.Text, HudAlign.Left, num2 - num - 4f * num7 - num8);
		c.Text(text, num2 - num7, y, num5 * 0.26f, (focus || held) ? MenuLook.Amber : MenuLook.Dim, HudAlign.Right);
		float num9 = num + num7;
		float num10 = num2 - num7;
		float num11 = num3 + num5 * 0.2f;
		float num12 = Math.Max(4f, num5 * 0.06f);
		float num13 = num10 - num9;
		c.Rect(new Rect(num9, num11, num13, num12), MenuLook.LineFaint);
		if (num6 > 0f)
		{
			c.Rect(new Rect(num9, num11, num13 * num6, num12), (focus || held) ? MenuLook.Amber : MenuLook.Faded(MenuLook.Amber, 0.7f));
		}
		int num14 = ((slider.Step > 0f) ? ((int)MathF.Round((slider.Max - slider.Min) / slider.Step)) : 0);
		if (num14 > 1 && num14 <= 20)
		{
			for (int i = 1; i < num14; i++)
			{
				c.Rect(new Rect(num9 + num13 * (float)i / (float)num14 - 0.75f, num11 - 3f, 1.5f, num12 + 6f), MenuLook.LineDim);
			}
		}
		float num15 = (held ? (num5 * 0.16f) : (num5 * 0.11f));
		c.Plate(new Rect(num9 + num13 * num6 - num15 / 2f, num11 + num12 / 2f - num5 * 0.14f, num15, num5 * 0.28f), num15 * 0.3f, (focus || held) ? MenuLook.Line : MenuLook.LineMid);
		return Rect.MinMaxRect(num9, num3, num10, num4);
	}

	internal static Rect Toggle(MenuCanvas c, Rect r, UIToggle toggle, bool focus)
	{
		float num = r.XMin();
		float num2 = r.XMax();
		float num3 = r.YMin();
		float num4 = r.YMax();
		float num5 = num4 - num3;
		bool value = toggle.Value;
		float num6 = num5 * 0.22f;
		float size = num5 * 0.26f;
		float num7 = num3 + num5 / 2f;
		float num8 = num5 * 0.9f;
		float num9 = num5 * 0.36f;
		float num10 = num2 - num6 - num8;
		string text = (value ? toggle.On : toggle.Off);
		float num11 = c.TextWidth(text, size);
		c.Text(toggle.Label, num + num6, num7, size, focus ? MenuLook.Line : MenuLook.Text, HudAlign.Left, num10 - num - 3f * num6 - num11);
		c.Text(text, num10 - num6 * 0.6f, num7, size, value ? MenuLook.Amber : MenuLook.Dim, HudAlign.Right);
		Rect box = new Rect(num10, num7 - num9 / 2f, num8, num9);
		c.Plate(box, num9 * 0.25f, MenuLook.Bay);
		c.Frame(box, num9 * 0.25f, focus ? MenuLook.Line : MenuLook.LineDim);
		float num12 = num9 - 6f;
		c.Plate(new Rect(value ? (num10 + num8 - 3f - num12 * 1.4f) : (num10 + 3f), num7 - num12 / 2f, num12 * 1.4f, num12), num12 * 0.25f, value ? MenuLook.Amber : MenuLook.LineMid);
		return Rect.MinMaxRect(num, num3, num2, num4);
	}

	internal static Rect Pick(MenuCanvas c, Rect r, UIPick pick, bool focus)
	{
		float num = r.XMin();
		float num2 = r.XMax();
		float num3 = r.YMin();
		float num4 = r.YMax();
		float num5 = num4 - num3;
		float num6 = num5 * 0.22f;
		float num7 = num5 * 0.26f;
		c.Text(pick.Label, num + num6, num4 - num5 * 0.32f, num7, focus ? MenuLook.Line : MenuLook.Text, HudAlign.Left, num2 - num - 2f * num6);
		float xmin = num + num6;
		float xmax = num2 - num6;
		Plates(c, Rect.MinMaxRect(xmin, num3 + num5 * 0.1f, xmax, num3 + num5 * 0.46f), pick, focus, num7 * 0.9f);
		return Rect.MinMaxRect(xmin, num3, xmax, num4);
	}

	internal static Rect Plates(MenuCanvas c, Rect r, UIPick pick, bool focus, float size)
	{
		float num = r.XMin();
		float num2 = r.YMin();
		float num3 = r.Height();
		float num4 = num3 / 6f;
		int count = pick.Count;
		float num5 = (r.Width() - num4 * (float)(count - 1)) / (float)count;
		int value = pick.Value;
		UIChoice uIChoice = pick as UIChoice;
		UISwatches uISwatches = pick as UISwatches;
		for (int i = 0; i < count; i++)
		{
			Rect box = new Rect(num + (float)i * (num5 + num4), num2, num5, num3);
			bool flag = i == value;
			if (uISwatches != null)
			{
				c.Plate(box, num3 * 0.2f, uISwatches.Colours[i]);
				c.Frame(box, num3 * 0.2f, flag ? MenuLook.Line : MenuLook.LineDim);
				if (flag)
				{
					c.Rect(new Rect(num + (float)i * (num5 + num4) + num5 * 0.2f, num2 - 4f, num5 * 0.6f, 2f), focus ? MenuLook.Line : MenuLook.LineMid);
				}
			}
			else
			{
				c.Plate(box, num3 * 0.2f, flag ? MenuLook.Faded(MenuLook.Amber, focus ? 0.9f : 0.7f) : MenuLook.Bay);
				c.Frame(box, num3 * 0.2f, flag ? MenuLook.Amber : MenuLook.LineDim);
				c.Text(uIChoice.Options[i], num + (float)i * (num5 + num4) + num5 / 2f, num2 + num3 / 2f, size, flag ? MenuLook.Ink : MenuLook.Body, HudAlign.Centre, num5 - 6f);
			}
		}
		return r;
	}
}
