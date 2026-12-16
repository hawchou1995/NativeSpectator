using System;
using ForgeCore;
using Player;
using UnityEngine;

namespace ForgeUI;

public sealed class HudVitals : HudWidget
{
	private HudCanvas? _canvas;

	private HudCanvas? _shade;

	private readonly LookSprite _pulseIcon = new LookSprite("heartbeat");

	private readonly LookSprite _cureIcon = new LookSprite("icon_disinfectionpack");

	private string _name = "";

	private string _upper = "";

	private string _from = "";

	private float _nextName;

	public HudLook Look { get; set; }

	internal HudVitals(HudLook look)
	{
		Look = look;
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
		_shade = new HudCanvas(hud, -100, -50, -5, -20, -8000);
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		HudCanvas canvas = _canvas;
		if (canvas == null || !canvas.Begin())
		{
			return;
		}
		HudLook look = Look;
		Shade(hud, look);
		GameVitals vitals = UIKit.Vitals;
		PlayerAgent local = Players.Local;
		if (local == null || local.WasCollected || !GameHudSettings.Show(HudPart.Statusbar))
		{
			canvas.End();
			return;
		}
		look = look.Scaled(GameHudSettings.Scale(HudPart.Statusbar));
		HudLookDraw.Begin(canvas, look);
		float num = HudLookDraw.Stage(canvas, look);
		if (now >= _nextName)
		{
			_nextName = now + 1f;
			_name = local.PlayerName ?? "";
		}
		string text = (look.UpperNames ? Upper(_name) : _name);
		Color colour = UIKit.PlayerColour(local.PlayerSlotIndex);
		float num2 = ((vitals.Downed || !vitals.Alive) ? 0f : vitals.Health);
		int n = (int)MathF.Round(num2 * 100f);
		bool flag = num2 < 0.35f;
		Color colour2 = (flag ? look.Danger : look.Text);
		Color colour3 = (flag ? look.Danger : (vitals.LowStamina ? look.Warn : look.Text));
		float px = look.Body * look.Scale;
		float num3 = ((look.Bar == HudBarStyle.Hatched) ? look.Em : look.Big) * look.Scale;
		int infection = (int)MathF.Round(Ease.Clamp01(vitals.Infection) * 100f);
		int heartRate = vitals.HeartRate;
		float beat = ((vitals.HeartLevel >= 0.5f) ? (1f - 0.55f * vitals.HeartPulse) : 1f);
		Sprite pulse = _pulseIcon.Get(look);
		Sprite icon = _cureIcon.Get(look);
		var (num4, _, _, num5) = HudLookDraw.Screen(hud);
		if (look.VitalsAt == HudVitalsPlace.BottomCentre)
		{
			float num6 = look.VitalsWidth * num;
			float num7 = (0f - num6) / 2f;
			float num8 = num5 + 48f * num;
			float num9 = 8f;
			float num10 = num3;
			float y = num8 + (num9 + 5f) * num + num10 / 2f;
			HudLookDraw.Font(canvas, look, look.Label);
			float num11 = num7 + canvas.Text(text, num7, y, px, look.Text) + 6f * num;
			HudLookDraw.Font(canvas, look, look.Face);
			num11 += canvas.Text(look.Figure(n), num11, y, num3, colour2, HudAlign.Left, look.BoldFigures) + 10f * num;
			Rate(canvas, look, num11, y, px, num, pulse, heartRate, beat, rightAligned: false);
			Cure(canvas, look, num7 + num6, y, px, num, icon, infection);
			float num12 = num8 + 6.5f * num;
			HudLookDraw.Bar(canvas, look, num7, num12, num6, 3f * num, num2, colour3, fromRight: false, 20, num);
			HudTeammates.Infection(canvas, look, num7, num12 - 4f * num, num6, 2f * num, vitals.Infection, num);
		}
		else
		{
			float num13 = look.VitalsWidth * num;
			float num14 = num4 + 80f * num;
			float num15 = num5 + 48f * num;
			bool flag2 = look.Bar == HudBarStyle.Hatched;
			float num16 = ((look.Stripe > 0f) ? 13f : 10f) * num;
			float num17 = 10f * num;
			float num18 = 22f * num;
			float num19 = num3;
			float num20 = 6f * num + num18 + 2f * num + num19 + (flag2 ? 8f : 7f) * num;
			float num21 = num15 + num20;
			if (look.Panel == HudPanelStyle.Plate)
			{
				canvas.Plate(num14 + num13 / 2f, num15 + num20 / 2f, num13, num20, 0f, look.Plate);
			}
			if (look.Stripe > 0f)
			{
				canvas.Rect(num14 + look.Stripe * num / 2f, num15 + num20 / 2f, look.Stripe * num, num20, colour);
			}
			if (look.EdgeRule > 0f)
			{
				canvas.Rect(num14 - look.EdgeRule * num, num15 + num20 / 2f, canvas.Unit, num20, HudLookDraw.Faded(look.Text, 0.3f));
			}
			float num22 = num21 - 6f * num - num18 / 2f;
			HudLookDraw.Font(canvas, look, look.Name);
			canvas.Text(canvas.FitText(text, px, look.BoldText, num13 - num16 - num17 - 70f * num), num14 + num16, num22, px, look.NamesInColour ? UIKitColors.Readable(colour) : look.Text, HudAlign.Left, look.BoldText);
			HudLookDraw.Font(canvas, look, look.Face);
			Rate(canvas, look, num14 + num13 - num17, num22, px, num, pulse, heartRate, beat, rightAligned: true);
			float num23 = num22 - num18 / 2f - 2f * num - num19 / 2f;
			float num24 = canvas.TextWidth(look.Figure(100), num3, look.BoldFigures);
			canvas.Text(look.Figure(n), num14 + num16, num23, num3, colour2, HudAlign.Left, look.BoldFigures);
			float num25 = canvas.TextWidth(look.Percent(100), px, look.BoldFigures) + 22f * num;
			float num26 = num14 + num16 + num24 + 8f * num;
			float num27 = num14 + num13 - num17 - num25 - 8f * num;
			float num28 = Math.Max(10f * num, num27 - num26);
			float num29 = (flag2 ? 6f : 6f) * num;
			float num30 = 3f * num;
			float num31 = num23 + (num29 + 2f * num + num30) / 2f - num29 / 2f;
			if (flag2)
			{
				Color colour4 = (flag ? look.Danger : look.Text);
				float height = num29 + 2f * num + num30 + 4f * num;
				canvas.Rect(num26 - 1f * num, num23, 2f * num, height, colour4);
				canvas.Rect(num26 + num28 + 1f * num, num23, 2f * num, height, colour4);
				num26 += 6f * num;
				num28 -= 12f * num;
			}
			HudLookDraw.Bar(canvas, look, num26, num31, num28, num29, num2, colour3, fromRight: false, 10, num);
			HudTeammates.Infection(canvas, look, num26, num31 - num29 / 2f - 2f * num - num30 / 2f, num28, num30, vitals.Infection, num);
			Cure(canvas, look, num14 + num13 - num17, num23, px, num, icon, infection);
		}
		canvas.End();
	}

	private void Shade(HudElement hud, HudLook look)
	{
		HudCanvas shade = _shade;
		if (shade != null && shade.Begin())
		{
			if (look.CornerShade)
			{
				float num = HudLookDraw.Stage(shade, look);
				(float Left, float Right, float Top, float Bottom) tuple = HudLookDraw.Screen(hud);
				float item = tuple.Left;
				float item2 = tuple.Right;
				float item3 = tuple.Top;
				float item4 = tuple.Bottom;
				Color colour = new Color(0f, 0f, 0f, 0.5f);
				shade.Sprite(UIKitSprites.Shade, item, item3, 1120f * num, 660f * num, colour);
				shade.Sprite(UIKitSprites.Shade, item2, item3, 960f * num, 1040f * num, colour);
				shade.Sprite(UIKitSprites.Shade, item, item4, 1040f * num, 440f * num, colour);
				shade.Sprite(UIKitSprites.Shade, item2, item4, 1120f * num, 400f * num, colour);
				shade.Sprite(UIKitSprites.Shade, 0f, item4, 520f * num, 240f * num, new Color(0f, 0f, 0f, 0.45f));
			}
			shade.End();
		}
	}

	private static void Rate(HudCanvas c, HudLook look, float x, float y, float px, float s, Sprite? pulse, int rate, float beat, bool rightAligned)
	{
		Color colour = HudLookDraw.Faded(look.Text, beat);
		string text = look.Figure(rate);
		if (rightAligned)
		{
			float num = c.Text(text, x, y, px, colour, HudAlign.Right, look.BoldFigures);
			if (pulse != null)
			{
				c.Icon(pulse, x - num - 11f * s, y, 18f * s, 18f * s, colour);
			}
			return;
		}
		if (pulse != null)
		{
			c.Icon(pulse, x + 8f * s, y, 18f * s, 18f * s, colour);
			x += 20f * s;
		}
		c.Text(text, x, y, px, colour, HudAlign.Left, look.BoldFigures);
	}

	private static void Cure(HudCanvas c, HudLook look, float right, float y, float px, float s, Sprite? icon, int infection)
	{
		float num = c.Text(look.Percent(infection), right, y, px, look.Infection, HudAlign.Right, look.BoldFigures);
		if (icon != null)
		{
			c.Icon(icon, right - num - 11f * s, y, 18f * s, 18f * s, look.Infection);
		}
	}

	private string Upper(string name)
	{
		if ((object)name != _from)
		{
			_from = name;
			_upper = name.ToUpperInvariant();
		}
		return _upper;
	}
}
