using System;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudResupply : HudWidget
{
	private const float InSeconds = 0.3f;

	private const float OutSeconds = 1f;

	private HudCanvas? _canvas;

	private readonly string?[] _amounts = new string[101];

	public HudLook Look { get; set; }

	public float Top { get; set; } = 430f;

	public UIText? Ammo { get; set; }

	public UIText? Medi { get; set; }

	public UIText? Tool { get; set; }

	public UIText? Self { get; set; }

	internal HudResupply(HudLook look)
	{
		Look = look;
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		HudCanvas canvas = _canvas;
		if (canvas == null || !canvas.Begin())
		{
			return;
		}
		HudLook look = Look;
		GameResupplies resupplies = UIKit.Resupplies;
		int count = resupplies.Count;
		if (count == 0)
		{
			canvas.End();
			return;
		}
		look = look.Scaled(GameHudSettings.Scale(HudPart.Inventory));
		HudLookDraw.Begin(canvas, look);
		float num = HudLookDraw.Stage(canvas, look);
		(float Left, float Right, float Top, float Bottom) tuple = HudLookDraw.Screen(hud);
		float item = tuple.Right;
		float item2 = tuple.Top;
		float num2 = item - 80f * num;
		float px = look.Body * look.Scale;
		float px2 = look.Meta * look.Scale;
		float num3 = ((look.Panel == HudPanelStyle.Bare) ? 18f : 22f) * num;
		float num4 = 26f * num;
		float lookListBottom = HudLoadout.LookListBottom;
		float num5 = (float.IsNaN(lookListBottom) ? (item2 - Top * num) : (item2 - lookListBottom * canvas.Unit - 6f * num)) - num4 / 2f;
		float unscaledTime = Frame.UnscaledTime;
		int num6 = 0;
		while (num6 < count)
		{
			Resupply resupply = resupplies.Get(num6);
			float num7 = unscaledTime - resupply.At;
			float num8 = Ease.OutCubic(Ease.Clamp01(num7 / 0.3f));
			float num9 = Ease.Clamp01((6f - num7) / 1f);
			canvas.Alpha = num8 * num9;
			float num10 = (1f - num8) * 20f * num;
			string text = resupply.Kind switch
			{
				ResupplyKind.Ammo => Word(Ammo, "resupply.ammo"),
				ResupplyKind.Medi => Word(Medi, "resupply.medi"),
				_ => Word(Tool, "resupply.tool"),
			};
			string text2 = Amount(resupply.Amount);
			bool giverIsLocal = resupply.GiverIsLocal;
			string text3 = ((resupply.Giver == null) ? "" : (giverIsLocal ? Word(Self, "resupply.self") : resupply.GiverName));
			Color colour = ((giverIsLocal || resupply.Giver == null) ? look.Dim : UIKitColors.Readable(resupply.GiverColour));
			HudLookDraw.Font(canvas, look, look.Label);
			float num11 = canvas.TextWidth(text, px, look.BoldText);
			HudLookDraw.Font(canvas, look, look.Face);
			float num12 = canvas.TextWidth(text2, px, look.BoldFigures);
			float num13 = ((text3.Length > 0) ? canvas.TextWidth(text3, px2) : 0f);
			float num14 = 3f * num + num3 + 8f * num + num11 + 8f * num + num12 + ((num13 > 0f) ? (8f * num + num13) : 0f) + 10f * num;
			float num15 = num2 - num14 + num10;
			if (look.Panel == HudPanelStyle.Plate)
			{
				canvas.Plate(num15 + num14 / 2f, num5, num14, num4, 0f, look.PlateLight);
			}
			float num16 = num15 + 3f * num;
			HudCanvas c = canvas;
			HudLook look2 = look;
			float x = num16 + num3 / 2f;
			float y = num5;
			float size = num3;
			HudLookDraw.PackIcon(c, look2, x, y, size, resupply.Kind switch
			{
				ResupplyKind.Ammo => ResourcePackKind.Ammo,
				ResupplyKind.Medi => ResourcePackKind.Medi,
				_ => ResourcePackKind.Tool,
			});
			num16 += num3 + 8f * num;
			HudLookDraw.Font(canvas, look, look.Label);
			num16 += canvas.Text(text, num16, num5, px, look.Text, HudAlign.Left, look.BoldText) + 8f * num;
			HudLookDraw.Font(canvas, look, look.Face);
			num16 += canvas.Text(text2, num16, num5, px, look.Text, HudAlign.Left, look.BoldFigures) + 8f * num;
			if (text3.Length > 0)
			{
				canvas.Text(text3, num16, num5, px2, colour);
			}
			num6++;
			num5 -= num4 + 5f * num;
		}
		canvas.Alpha = 1f;
		canvas.End();
	}

	private string Word(UIText? text, string key)
	{
		if (text == null)
		{
			return UIKit.Kit.Text(key);
		}
		return Show(text);
	}

	private string Amount(float share)
	{
		int num = Math.Clamp((int)MathF.Round(share * 100f), 0, 100);
		ref string reference = ref _amounts[num];
		return reference ?? (reference = "+" + Look.Percent(num));
	}
}
