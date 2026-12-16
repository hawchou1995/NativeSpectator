using System;
using UnityEngine;

namespace ForgeUI;

internal static class MenuTooltip
{
	private static readonly Color Box = new Color(0.03f, 0.04f, 0.047f, 0.94f);

	private const float MaxLine = 30f;

	internal static void Draw(MenuCanvas canvas, Rect anchor, string text, float size, Rect bounds)
	{
		if (!string.IsNullOrEmpty(text))
		{
			float num = size * 0.6f;
			float num2 = Math.Max(size * 4f, bounds.Width() - 2f * num);
			float num3 = Math.Min(num2, size * 30f);
			float num4 = canvas.TextWidth(text, size);
			bool num5 = num4 > num3;
			float num6 = (num5 ? Math.Min(num3, num4 * 0.6f) : num4);
			float num7 = num6 + 2f * num;
			float num8 = (num5 ? (size * 3.1f) : (size * 1.7f));
			bool below;
			(float X, float Y) tuple = TooltipLayout.Place(anchor.CenterX(), anchor.CenterY(), anchor.Height() / 2f, num7, num8, size * 0.4f, bounds.CenterX(), bounds.CenterY(), bounds.Width() / 2f, bounds.Height() / 2f, out below);
			float item = tuple.X;
			float item2 = tuple.Y;
			Rect box = new Rect(item - num7 / 2f, item2 - num8 / 2f, num7, num8);
			float cut = Math.Min(num8, size * 1.7f) * 0.22f;
			canvas.Plate(box, cut, Box);
			canvas.Frame(box, cut, MenuLook.LineDim);
			if (num5)
			{
				canvas.Paragraph(text, new Rect(item - num6 / 2f, item2 - num8 / 2f + size * 0.25f, num6, num8 - size * 0.5f), size, MenuLook.Text);
			}
			else
			{
				canvas.Text(text, item, item2, size, MenuLook.Text, HudAlign.Centre, num2);
			}
		}
	}
}
