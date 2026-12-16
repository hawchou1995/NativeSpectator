using System;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class PickerFrameSkin
{
	private readonly MenuCanvas _canvas;

	private readonly MenuCanvas _more;

	internal PickerFrameSkin(Transform parent, SpriteRenderer like, TextMeshPro? text)
	{
		_canvas = new MenuCanvas(parent, "ForgeUI.Frame", like, text, like.sortingOrder + 2);
		_more = new MenuCanvas(parent, "ForgeUI.MoreBelow", like, null, like.sortingOrder + 40);
		_more.Show(shown: false);
	}

	internal void ShowMore(bool shown)
	{
		_more.Show(shown);
	}

	internal Rect Draw(Rect bar, string heading, bool gear, bool gearOn, Rect edge)
	{
		float num = Math.Min(28f, edge.height);
		_more.Begin();
		_more.Plate(new Rect(edge.center.x - num * 1.4f, edge.center.y - num / 2f, num * 2.8f, num), num * 0.3f, MenuLook.Raised);
		_more.Frame(new Rect(edge.center.x - num * 1.4f, edge.center.y - num / 2f, num * 2.8f, num), num * 0.3f, MenuLook.LineMid);
		_more.Picture(UIKitSprites.Arrow(ArrowDirection.Down), new Rect(edge.center.x - num * 0.35f, edge.center.y - num * 0.35f, num * 0.7f, num * 0.7f), MenuLook.Amber);
		_more.End();
		MenuCanvas canvas = _canvas;
		Rect rect = default(Rect);
		canvas.Begin();
		if (heading.Length > 0)
		{
			float height = bar.height;
			float num2 = Math.Min(12f, height * 0.3f);
			canvas.Plate(bar, num2, MenuLook.Raised);
			canvas.Frame(bar, num2, MenuLook.Line);
			canvas.Rect(Rect.MinMaxRect(bar.xMin + num2, bar.yMax - 4f, bar.xMin + Math.Min(bar.width, 260f), bar.yMax - 1f), MenuLook.Amber);
			float num3 = bar.xMax - 16f;
			if (gear)
			{
				rect = new Rect(bar.xMax - height - 6f, bar.yMin + 4f, height, height - 8f);
				canvas.Plate(rect, num2 * 0.6f, gearOn ? MenuLook.Faded(MenuLook.Amber, 0.25f) : MenuLook.Bay);
				canvas.Frame(rect, num2 * 0.6f, gearOn ? MenuLook.Amber : MenuLook.LineDim);
				float num4 = rect.height * 0.62f;
				canvas.Picture(UIKitSprites.Gear, new Rect(rect.center.x - num4 / 2f, rect.center.y - num4 / 2f, num4, num4), gearOn ? MenuLook.Amber : MenuLook.Line);
				num3 = rect.xMin - 16f;
			}
			canvas.Text(heading, bar.xMin + 18f, bar.center.y, height * 0.42f, MenuLook.Line, HudAlign.Left, num3 - bar.xMin - 18f, rich: false, shrink: false);
		}
		canvas.End();
		return rect;
	}

	internal void Destroy()
	{
		_canvas.Destroy();
		_more.Destroy();
	}
}
