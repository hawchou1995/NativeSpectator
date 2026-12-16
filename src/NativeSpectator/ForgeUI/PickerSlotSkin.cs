using CellMenu;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class PickerSlotSkin
{
	private readonly MenuCanvas _canvas;

	private PickerSlotSkin(MenuCanvas canvas)
	{
		_canvas = canvas;
	}

	internal static PickerSlotSkin? On(CM_LobbyScrollItem slot, TextMeshPro? text)
	{
		SpriteRenderer componentInChildren = slot.GetComponentInChildren<SpriteRenderer>(includeInactive: true);
		if (componentInChildren == null || text == null)
		{
			Plugin.Error("ui-picker-slot-has-no-sprite", "A picker slot has no sprite or text to draw its tile with; it shows the game's button.");
			return null;
		}
		MenuCanvas menuCanvas = new MenuCanvas(slot.transform, "ForgeUI.SlotTile", componentInChildren, text, MenuCanvas.TopOrder(slot) + 1);
		menuCanvas.VeilOriginals();
		return new PickerSlotSkin(menuCanvas);
	}

	internal void Draw(Rect box, PickerCard data, int number, bool chosen)
	{
		MenuCanvas canvas = _canvas;
		Rect box2 = box;
		float height = box2.height;
		float width = box2.width;
		Sprite sprite = PickerSkin.Picture(data.Icon);
		bool num = sprite == null;
		canvas.Begin();
		canvas.Plate(box2, 12f, chosen ? MenuLook.Raised : MenuLook.Panel);
		canvas.Frame(box2, 12f, chosen ? MenuLook.Line : MenuLook.LineDim);
		canvas.Rect(Rect.MinMaxRect(box2.xMin + 3f, box2.yMin + 3f, box2.xMin + (chosen ? 9f : 7f), box2.yMax - 12f - 2f), data.Accent ?? (chosen ? MenuLook.Amber : MenuLook.LineDim));
		if (number > 0)
		{
			canvas.Text(MenuLook.Number(number), box2.xMax - 12f, box2.yMax - 15f, 16f, chosen ? MenuLook.Line : MenuLook.Dim, HudAlign.Right);
		}
		else if (data.Equipped > 0)
		{
			Rect box3 = new Rect(box2.xMax - 34f, box2.yMax - 32f, 24f, 24f);
			canvas.Plate(box3, 6f, MenuLook.Amber);
			canvas.Picture(UIKitSprites.Tick, MenuCanvas.Inset(box3, 4f), MenuLook.Ink);
		}
		Color colour = (num ? MenuLook.Dim : (chosen ? MenuLook.Line : MenuLook.Text));
		Rect box4;
		if (height >= 100f)
		{
			box4 = Rect.MinMaxRect(box2.xMin + 24f, box2.yMin + 46f, box2.xMax - 40f, box2.yMax - 10f);
			canvas.Text(data.Title, box2.xMin + 18f, box2.yMin + 25f, 22f, colour, HudAlign.Left, width - 36f);
		}
		else
		{
			box4 = Rect.MinMaxRect(box2.xMin + 16f, box2.yMin + 6f, box2.xMin + 16f + height * 1.3f, box2.yMax - 6f);
			canvas.Text(data.Title, box4.xMax + 14f, box2.center.y, 22f, colour, HudAlign.Left, box2.xMax - 40f - box4.xMax - 14f);
		}
		if (sprite != null)
		{
			canvas.Icon(sprite, box4, Color.white);
		}
		else
		{
			Vector2 center = box4.center;
			canvas.Rect(new Rect(center.x - 9f, center.y - 1f, 18f, 2f), MenuLook.LineDim);
			canvas.Rect(new Rect(center.x - 1f, center.y - 9f, 2f, 18f), MenuLook.LineDim);
		}
		if (chosen)
		{
			canvas.Picture(UIKitSprites.Arrow(ArrowDirection.Right), new Rect(box2.xMax + 4f, box2.center.y - 9f, 12f, 18f), MenuLook.Line);
		}
		canvas.End();
	}
}
