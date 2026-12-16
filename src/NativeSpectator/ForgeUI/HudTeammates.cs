using System;
using System.Collections.Generic;
using SNetwork;
using UnityEngine;

namespace ForgeUI;

public sealed class HudTeammates : HudWidget
{
	private const int MaxRows = 8;

	private const float HeaderHeight = 22f;

	private const float CellGap = 2f;

	private const float CellLean = 2f;

	private const float CellHeight = 5f;

	private readonly float[] _troubleSince = new float[8];

	private readonly int[] _healthShown = new int[8];

	private readonly string[] _healthText = new string[8];

	private TeammateTag[] _tags = new TeammateTag[4];

	private bool[] _tagShown = new bool[4];

	private HudCanvas? _canvas;

	private const float CellW = 44f;

	private const float CellH = 20f;

	private const float CellBar = 4f;

	private const float ConsumableW = 32f;

	private const float ChipSize = 22f;

	private const float CountW = 22.5f;

	private const float Gap = 5f;

	private readonly string[] _upperOf = new string[8];

	private readonly string[] _upperFrom = new string[8];

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public Func<SNet_Player, Sprite?>? Icon { get; set; }

	public Color IconColour { get; set; } = UIKitColors.Faded(UIKitColors.Orange, 0.95f);

	public UIText Header { get; set; } = UIText.Empty;

	public Sprite? HeaderIcon { get; set; }

	public Color RowBacking { get; set; } = UIKitColors.Faded(UIKitColors.Plate, 0.34f);

	public Color RowFrame { get; set; } = Color.clear;

	public float Chamfer { get; set; } = 8f;

	public int Segments { get; set; }

	public bool ShowNumber { get; set; } = true;

	public bool ShowInfection { get; set; } = true;

	public Color InfectionColour { get; set; } = new Color(0.35f, 0.85f, 0.45f, 0.9f);

	public bool ShowAmmo { get; set; } = true;

	public int AmmoCells { get; set; } = 4;

	public float AmmoWarnBelow { get; set; } = 0.25f;

	public Color AmmoWarnColour { get; set; } = UIKitColors.Amber;

	public float RowHeight { get; set; } = 38f;

	public float RowStep { get; set; } = 46f;

	public float Width { get; set; } = 300f;

	public HudLook? Look { get; set; }

	internal HudTeammates()
	{
		for (int i = 0; i < 8; i++)
		{
			_troubleSince[i] = -1f;
			_healthShown[i] = -1;
			_healthText[i] = "";
		}
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		HudLook look = Look;
		if (look != null)
		{
			TickLook(hud, look, now);
			return;
		}
		float unit = _canvas.Unit;
		GameTeammates teammates = UIKit.Teammates;
		int num = Math.Min(teammates.Count, 8);
		float num2 = Width * unit;
		float num3 = RowStep * unit;
		float num4 = RowHeight * unit;
		string text = Show(Header);
		int num5;
		float num6;
		if (num > 0)
		{
			if (text.Length <= 0)
			{
				num5 = ((HeaderIcon != null) ? 1 : 0);
				if (num5 == 0)
				{
					goto IL_0098;
				}
			}
			else
			{
				num5 = 1;
			}
			num6 = 22f * unit;
			goto IL_00a6;
		}
		num5 = 0;
		goto IL_0098;
		IL_00a6:
		float num7 = num6;
		float num8 = num7 + ((num > 0) ? ((float)(num - 1) * num3 + num4) : 0f);
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		int item2 = tuple.Y;
		float num9 = ScreenMath.Span(item, num2);
		float num10 = ScreenMath.Span(item2, num8) + num8;
		if (num5 != 0)
		{
			float num11 = num10 - num7 / 2f + 2f * unit;
			float num12 = num9;
			if (HeaderIcon != null)
			{
				_canvas.Icon(HeaderIcon, num12 + 7f * unit, num11, 12f * unit, 12f * unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.6f));
				num12 += 18f * unit;
			}
			if (text.Length > 0)
			{
				num12 += _canvas.Text(text, num12, num11, 12f, UIKitColors.Faded(UIKitColors.Cockpit, 0.72f), HudAlign.Left, bold: true) + 8f * unit;
			}
			float num13 = num9 + num2 - 6f * unit;
			if (num13 > num12)
			{
				_canvas.Rect((num12 + num13) / 2f, num11, num13 - num12, unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.2f));
			}
			_canvas.Rect(num13 + 0.5f * unit, num11 - 0.5f * unit, unit, 7f * unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.45f));
			num10 -= num7;
		}
		float cut = Chamfer * unit;
		int num14 = 0;
		while (num14 < num)
		{
			TeammateState teammateState = teammates.Get(num14);
			float num15 = num10 - num4 / 2f;
			Sprite sprite = null;
			try
			{
				if (Icon != null)
				{
					sprite = Icon(teammateState.Player);
				}
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-teammates-picture-callback-failed-turned-off", "Teammates '" + base.Id + "' picture callback failed and is turned off: " + ex);
				Icon = null;
			}
			bool flag = teammateState.Downed || !teammateState.Alive || teammateState.Held == PlayerHold.Grabbed;
			if (flag)
			{
				if (_troubleSince[num14] < 0f)
				{
					_troubleSince[num14] = now;
				}
			}
			else
			{
				_troubleSince[num14] = -1f;
			}
			float num16 = GaugeMath.CriticalAlpha(MeterPulse.FlashThenSteady, flag ? (now - _troubleSince[num14]) : (-1f), now);
			Color color = (flag ? UIKitColors.Faded(UIKitColors.Red, 0.95f * num16) : UIKitColors.Faded(UIKitColors.Cockpit, 0.92f));
			if (RowBacking.a > 0f)
			{
				_canvas.Plate(num9 + num2 / 2f, num15, num2, num4, cut, RowBacking);
			}
			if (flag)
			{
				_canvas.Frame(num9 + num2 / 2f, num15, num2, num4, cut, UIKitColors.Faded(UIKitColors.Red, 0.8f * num16));
			}
			else if (RowFrame.a > 0f)
			{
				_canvas.Frame(num9 + num2 / 2f, num15, num2, num4, cut, RowFrame);
			}
			_canvas.Rect(num9 + 4f * unit, num15, 2f * unit, Math.Max(unit, num4 - 16f * unit), flag ? color : UIKitColors.Faded(UIKitColors.Cockpit, 0.55f));
			float num17 = num9 + 12f * unit;
			float y = num15 + 7f * unit;
			if (sprite != null)
			{
				_canvas.Icon(sprite, num17 + 8f * unit, y, 14f * unit, 14f * unit, flag ? color : IconColour);
			}
			else
			{
				_canvas.Rect(num17 + 7.5f * unit, y, 9f * unit, 1.5f * unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.42f));
			}
			num17 += 22f * unit;
			float num18 = num17 + _canvas.Text(teammateState.Name, num17, y, 14f, color) + 6f * unit;
			if (teammateState.Speaking)
			{
				_canvas.Rect(num18 + 1.5f * unit, y, 2.5f * unit, 9f * unit, UIKitColors.Orange);
				num18 += 9f * unit;
			}
			if (flag)
			{
				string text2 = ((teammateState.Held == PlayerHold.Grabbed) ? UIKit.Kit.Text("teammates.grabbed") : UIKit.Kit.Text("teammates.downed"));
				_canvas.Text(text2, num18, y, 12f, color, HudAlign.Left, bold: true);
			}
			float num19 = num9 + num2 - 9f * unit;
			if (ShowAmmo && teammateState.Ammo >= 0f)
			{
				_canvas.CellGauge(num19 - 2.5f * unit, num15, 5f * unit, Math.Max(unit, num4 - 14f * unit), AmmoCells, teammateState.Ammo, AmmoWarnBelow, UIKitColors.Faded(UIKitColors.Cockpit, 0.85f), AmmoWarnColour);
				num19 -= 12f * unit;
			}
			if (ShowNumber)
			{
				int num20 = (int)MathF.Round(Ease.Clamp01(teammateState.Health) * 100f);
				if (num20 != _healthShown[num14])
				{
					_healthShown[num14] = num20;
					_healthText[num14] = NumberText.Count(num20);
				}
				num19 -= _canvas.Text(_healthText[num14], num19, y, 13f, color, HudAlign.Right, bold: true) + 6f * unit;
			}
			List<TeammateTagSource> all = TeammateTags.All;
			if (_tags.Length < all.Count)
			{
				_tags = new TeammateTag[all.Count * 2];
				_tagShown = new bool[all.Count * 2];
			}
			for (int i = 0; i < all.Count; i++)
			{
				TeammateTagSource teammateTagSource = all[i];
				_tagShown[i] = teammateTagSource.Place == TeammateTagPlace.Row && teammateTagSource.Read(teammateState.Player, out _tags[i]);
				if (_tagShown[i])
				{
					TeammateTag teammateTag = _tags[i];
					Color colour = (flag ? color : (teammateTag.Colour ?? teammateTagSource.Colour));
					if (!string.IsNullOrEmpty(teammateTag.Text) && num19 - num18 > 24f * unit)
					{
						num19 -= _canvas.Text(teammateTag.Text, num19, y, 12f, colour, HudAlign.Right, bold: true) + 5f * unit;
					}
					if (teammateTag.Icon != null && num19 - num18 > 16f * unit)
					{
						_canvas.Icon(teammateTag.Icon, num19 - 6f * unit, y, 12f * unit, 12f * unit, colour);
						num19 -= 17f * unit;
					}
				}
			}
			float num21 = num17;
			float width = Math.Max(10f * unit, num9 + num2 - (ShowAmmo ? 23f : 10f) * unit - num21);
			float num22 = num15 - 6f * unit;
			Color colour2 = UIKitColors.Faded(UIKitColors.Tone(MeterMath.Tone(teammateState.Health, 0.4f, 0.25f, higherIsWorse: false), UIKitColors.Cockpit), 0.92f * (flag ? num16 : 1f));
			if (Segments > 0)
			{
				Cells(num21, num22, width, teammateState.Health, colour2, unit);
			}
			else
			{
				Bar(num21, num22, width, 3f * unit, teammateState.Health, colour2);
			}
			float num23 = num22 - ((Segments > 0) ? 5.5f : 4f) * unit;
			if (ShowInfection && teammateState.Infection > 0f)
			{
				Bar(num21, num23, width, 1.5f * unit, teammateState.Infection, InfectionColour);
				num23 -= 3f * unit;
			}
			for (int j = 0; j < all.Count; j++)
			{
				if (_tagShown[j])
				{
					float? bar = _tags[j].Bar;
					if (bar.HasValue)
					{
						float valueOrDefault = bar.GetValueOrDefault();
						Bar(num21, num23, width, 1.5f * unit, valueOrDefault, _tags[j].Colour ?? all[j].Colour);
						num23 -= 3f * unit;
					}
				}
			}
			num14++;
			num10 -= num3;
		}
		_canvas.End();
		return;
		IL_0098:
		num6 = 0f;
		goto IL_00a6;
	}

	private void Bar(float left, float y, float width, float height, float value, Color colour)
	{
		value = Ease.Clamp01(value);
		_canvas.Rect(left + width / 2f, y, width, height, UIKitColors.Faded(UIKitColors.Cockpit, 0.13f));
		if (value > 0f)
		{
			_canvas.Rect(left + width * value / 2f, y, width * value, height, colour);
		}
	}

	private void Cells(float left, float y, float width, float value, Color colour, float u)
	{
		int segments = Segments;
		float num = 2f * u;
		float num2 = 2f * u;
		float height = 5f * u;
		float num3 = (width - num * (float)(segments - 1)) / (float)segments;
		if (num3 <= 0f)
		{
			Bar(left, y, width, 3f * u, value, colour);
			return;
		}
		value = Ease.Clamp01(value);
		for (int i = 0; i < segments; i++)
		{
			float num4 = left + (float)i * (num3 + num);
			float num5 = GaugeMath.Segment(value, i, segments);
			_canvas.Skew(num4 + num3 / 2f, y, num3, height, num2, UIKitColors.Faded(UIKitColors.Cockpit, 0.12f));
			if (num5 > 0f)
			{
				_canvas.Skew(num4 + num3 * num5 / 2f, y, num3 * num5, height, num2 * num5, colour);
			}
		}
	}

	private void TickLook(HudElement hud, HudLook look, float now)
	{
		HudCanvas canvas = _canvas;
		if (!GameHudSettings.Show(HudPart.Statusbar))
		{
			canvas.End();
			return;
		}
		look = look.Scaled(GameHudSettings.Scale(HudPart.Statusbar));
		HudLookDraw.Begin(canvas, look);
		float num = HudLookDraw.Stage(canvas, look);
		GameTeammates teammates = UIKit.Teammates;
		int num2 = Math.Min(teammates.Count, 8);
		if (num2 == 0)
		{
			canvas.End();
			return;
		}
		bool flag = look.Panel == HudPanelStyle.Bare;
		bool flag2 = look.Bar == HudBarStyle.Hatched;
		float num3 = (flag ? 40f : 44f) * num;
		float num4 = (flag ? 18f : 20f) * num;
		float num5 = (flag ? 30f : 32f) * num;
		float num6 = (flag ? 18f : 22f) * num;
		float num7 = (flag ? 4f : 5f) * num;
		float num8 = (flag ? 0f : ((look.Stripe > 0f) ? 13f : 10f)) * num;
		float num9 = (flag ? 0f : 10f) * num;
		float num10 = 3f * num3 + num6 + 3f * num + 22.5f * num + num5 + 5f * num7;
		float num11 = num8 + num10 + num9;
		float num12 = 18f * num;
		float num13 = 7f + (flag ? 1f : 2f) + 1f;
		float num14 = (flag ? 0f : 8f) * num + num12 + 2f * num + num13 * num + 3f * num + num4 + 4f * num + 2f * num;
		float num15 = num14 + (flag ? 6f : (flag2 ? 0f : 3f)) * num;
		(float Left, float Right, float Top, float Bottom) tuple = HudLookDraw.Screen(hud);
		float item = tuple.Left;
		float item2 = tuple.Bottom;
		float num16 = item + 80f * num;
		float num17 = item2 + look.MatesBottom * num;
		float num18 = (float)num2 * num15 - (num15 - num14);
		if (flag2)
		{
			canvas.Plate(num16 + num11 / 2f, num17 + num18 / 2f + 4.5f * num, num11, num18 + 9f * num, 0f, look.Plate);
			if (look.EdgeRule > 0f)
			{
				canvas.Rect(num16 - look.EdgeRule * num, num17 + num18 / 2f, canvas.Unit, num18 + 9f * num, HudLookDraw.Faded(look.Text, 0.3f));
			}
		}
		bool flag3 = ((int)(now / 0.2f) & 1) == 0;
		float px = look.Body * look.Scale;
		float px2 = look.Meta * look.Scale;
		for (int i = 0; i < num2; i++)
		{
			TeammateState teammateState = teammates.Get(i);
			TeammateGear gear = teammateState.Gear;
			float num19 = num17 + num18 - (float)i * num15;
			bool flag4 = teammateState.Downed || !teammateState.Alive;
			bool flag5 = teammateState.Held == PlayerHold.Grabbed;
			bool flag6 = !flag4 && teammateState.Health < 0.35f;
			Color colour = UIKit.PlayerColour(teammateState.Slot);
			if (!flag && !flag2)
			{
				canvas.Plate(num16 + num11 / 2f, num19 - num14 / 2f, num11, num14, 0f, look.Plate);
			}
			if (!flag && look.Stripe > 0f)
			{
				canvas.Rect(num16 + look.Stripe * num / 2f, num19 - num14 / 2f, look.Stripe * num, num14, colour);
			}
			if (flag2 && i > 0)
			{
				canvas.Rect(num16 + num11 / 2f, num19 + (num15 - num14) / 2f, num11 - 20f * num, canvas.Unit, HudLookDraw.Faded(look.Text, 0.12f));
			}
			float num20 = num16 + num8;
			float num21 = num19 - (flag ? 0f : (3f * num)) - num12 / 2f;
			if (look.NameDot)
			{
				canvas.Plate(num20 + 3f * num, num21, 6f * num, 6f * num, 1.8f * num, colour);
				num20 += 12f * num;
			}
			int n = ((!flag4) ? ((int)MathF.Round(Ease.Clamp01(teammateState.Health) * 100f)) : 0);
			string text = look.Figure(n);
			float num22 = Math.Max(28f * num, canvas.TextWidth(text, px, look.BoldFigures));
			float val = (flag ? 130f : (num16 + num11 - num9 - num22 - 8f * num - num20)) * 1f;
			string text2 = Name(teammateState.Name, look, i);
			HudLookDraw.Font(canvas, look, look.Name);
			string text3 = canvas.FitText(text2, px, look.BoldText, Math.Min(val, 130f * num));
			float val2 = canvas.Text(text3, num20, num21, px, look.NamesInColour ? UIKitColors.Readable(colour) : look.Text, HudAlign.Left, look.BoldText);
			HudLookDraw.Font(canvas, look, look.Face);
			Color colour2 = ((flag4 || flag6) ? look.Danger : look.Text);
			if (flag)
			{
				canvas.Text(text, num20 + Math.Max(val2, 58f * num) + 8f * num, num21, px, colour2, HudAlign.Left, look.BoldFigures);
			}
			else
			{
				canvas.Text(text, num16 + num11 - num9, num21, px, colour2, HudAlign.Right, look.BoldFigures);
			}
			float num23 = num16 + num8;
			float width = num10;
			float num24 = num21 - num12 / 2f - 2f * num - 2f * num;
			Color text4 = look.Text;
			Color colour3 = ((flag4 || flag6) ? look.Danger : ((flag5 && flag3) ? look.Danger : text4));
			HudLookDraw.Bar(canvas, look, num23, num24, width, (flag ? 3f : 4f) * num, flag4 ? 0f : teammateState.Health, colour3, fromRight: false, 10, num);
			float num25 = num24 - (flag ? 3f : 4f) * num - 0.5f * num;
			if (teammateState.Infection >= 0f)
			{
				Infection(canvas, look, num23, num25, width, 3f * num, teammateState.Infection, num);
			}
			float y = num25 - 3.5f * num - num4 / 2f;
			float num26 = num23;
			Item(canvas, look, gear.Primary, num26, y, num3, num4, num);
			num26 += num3 + num7;
			Item(canvas, look, gear.Special, num26, y, num3, num4, num);
			num26 += num3 + num7;
			Item(canvas, look, gear.Tool, num26, y, num3, num4, num);
			num26 += num3 + num7;
			if (gear.Pack != 0)
			{
				HudLookDraw.PackIcon(canvas, look, num26 + num6 / 2f, y, num6, gear.Pack);
				canvas.Text(look.Times(gear.PackUses), num26 + num6 + 3f * num, y, px2, look.Text, HudAlign.Left, look.BoldFigures);
			}
			num26 += num6 + 3f * num + 22.5f * num + num7;
			if (gear.Consumable != null || gear.Consumables > 0)
			{
				HudLookDraw.Cell(canvas, look, num26, y, num5, num4, gear.Consumable, -1f, infinite: false, num);
			}
		}
		canvas.End();
	}

	private static void Item(HudCanvas c, HudLook look, TeammateItem item, float left, float y, float width, float height, float s)
	{
		if (!item.Present)
		{
			HudLookDraw.Cell(c, look, left, y, width, height, null, -1f, infinite: false, s);
		}
		else
		{
			HudLookDraw.Cell(c, look, left, y, width, height, item.Icon, item.Ammo, item.Infinite, s);
		}
	}

	internal static void Infection(HudCanvas c, HudLook look, float left, float y, float width, float height, float value, float s)
	{
		if (look.Bar == HudBarStyle.Cells)
		{
			HudLookDraw.Bar(c, look, left, y, width, height, value, look.Infection, fromRight: true, 10, s, look.Line);
			return;
		}
		value = Ease.Clamp01(value);
		c.Rect(left + width / 2f, y, width, height, look.Line);
		if (value > 0f)
		{
			c.Rect(left + width - width * value / 2f, y, width * value, height, look.Infection);
		}
	}

	private string Name(string name, HudLook look, int row)
	{
		if (!look.UpperNames)
		{
			return name;
		}
		if ((object)_upperFrom[row] != name)
		{
			_upperFrom[row] = name;
			_upperOf[row] = name.ToUpperInvariant();
		}
		return _upperOf[row];
	}
}
