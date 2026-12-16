using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class PickerColumnSkin
{
	private readonly MenuCanvas _canvas;

	internal PickerColumnSkin(Transform parent, SpriteRenderer like, TextMeshPro? text)
	{
		_canvas = new MenuCanvas(parent, "ForgeUI.ColumnPanel", like, text, like.sortingOrder + 1);
	}

	internal void Draw(Rect box, string heading, Rect up, Rect down, bool above, bool below)
	{
		MenuCanvas canvas = _canvas;
		canvas.Begin();
		canvas.Plate(box, 16f, MenuLook.Ink);
		canvas.Frame(box, 16f, MenuLook.LineMid);
		canvas.Text(heading, box.xMin + 18f, box.yMax - 22f, 16f, MenuLook.Dim, HudAlign.Left, box.width - 36f);
		canvas.Rect(Rect.MinMaxRect(box.xMin + 18f, box.yMax - 41f, box.xMax - 18f, box.yMax - 39.5f), MenuLook.LineDim);
		Arrow(canvas, up, ArrowDirection.Up, above);
		Arrow(canvas, down, ArrowDirection.Down, below);
		canvas.End();
	}

	private static void Arrow(MenuCanvas c, Rect strip, ArrowDirection direction, bool lit)
	{
		if (!(strip.height <= 0f))
		{
			c.Picture(UIKitSprites.Arrow(direction), new Rect(strip.center.x - 9f, strip.center.y - 6f, 18f, 12f), lit ? MenuLook.Line : MenuLook.LineDim);
		}
	}
}
