using System;
using System.Collections.Generic;
using Gear;
using Player;
using UnityEngine;

namespace ForgeUI;

public sealed class HudLoadout : HudWidget
{
	private const int MaxRows = 12;

	private const int SlotKinds = 16;

	private readonly float[] _height = new float[12];

	private readonly InventorySlot[] _slotOf = new InventorySlot[12];

	private readonly int[] _clip = new int[12];

	private readonly int[] _reserve = new int[12];

	private readonly int[] _percent = new int[12];

	private readonly string[] _clipText = new string[12];

	private readonly string[] _reserveText = new string[12];

	private readonly string[] _pairText = new string[12];

	private readonly string[] _percentText = new string[12];

	private readonly float[] _flashAt = new float[12];

	private readonly float[] _emptySince = new float[12];

	private readonly Sprite?[] _markIcon = new Sprite[16];

	private readonly UIText?[] _markKind = new UIText[16];

	private readonly bool[] _locked = new bool[16];

	private HudCanvas? _canvas;

	private bool _primed;

	private int _count;

	private float _lastPrepare = -1f;

	private float _total;

	private float _carryHeight;

	private float _titleHeight;

	private const string Infinite = "∞";

	private const float CardPlate = 0.62f;

	private const float CardFrame = 0.45f;

	private readonly LookSprite _carryIcon = new LookSprite("symbol_carry_item");

	private readonly LookSprite _ammoIcon = new LookSprite("symbol_ammo_bullet");

	private readonly List<string> _nameLines = new List<string>();

	private string _wrappedName = "";

	private float _wrappedRoom = -1f;

	private float _wrappedPx = -1f;

	private int _packVersion = -1;

	private ResourcePackKind _packKind;

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public UIText Title { get; set; } = UIText.Empty;

	public float CardWidth { get; set; } = 340f;

	public float CardHeight { get; set; } = 132f;

	public float RowWidth { get; set; } = 300f;

	public float RowHeight { get; set; } = 26f;

	public float RowGap { get; set; } = 6f;

	public bool CellStrip { get; set; } = true;

	public bool KindLabels { get; set; } = true;

	public Func<InventorySlot, LoadoutAmmo?>? AmmoSource { get; set; }

	public Color Accent { get; set; } = UIKitColors.Orange;

	public float LowAt { get; set; } = 0.15f;

	public HudLook? Look { get; set; }

	internal static float LookListBottom { get; private set; } = float.NaN;

	internal HudLoadout()
	{
		for (int i = 0; i < 12; i++)
		{
			_clip[i] = (_reserve[i] = (_percent[i] = int.MinValue));
			_clipText[i] = (_reserveText[i] = (_pairText[i] = (_percentText[i] = "")));
			_flashAt[i] = -10f;
			_emptySince[i] = -1f;
		}
	}

	public void Mark(InventorySlot slot, Sprite? icon, UIText? kind)
	{
		if (slot < (InventorySlot)16)
		{
			_markIcon[(uint)slot] = icon;
			_markKind[(uint)slot] = kind;
		}
	}

	public void Lock(InventorySlot slot, bool locked)
	{
		if (slot < (InventorySlot)16)
		{
			_locked[(uint)slot] = locked;
		}
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
	}

	internal override void Prepare(HudElement hud, float now)
	{
		float num = ((_lastPrepare < 0f) ? 0f : Math.Clamp(now - _lastPrepare, 0f, 0.1f));
		_lastPrepare = now;
		if (_canvas == null || !hud.Visible)
		{
			_primed = false;
			return;
		}
		if (Look != null)
		{
			_primed = false;
			return;
		}
		float num2 = ((hud.HalfHeight > 0f) ? (hud.HalfHeight / 540f) : 1f);
		GameInventory inventory = UIKit.Inventory;
		int num3 = Math.Min(inventory.Count, 12);
		float num4 = CardHeight * num2;
		float num5 = RowHeight * num2;
		float num6 = RowGap * num2;
		float num7 = 1f - MathF.Exp((0f - num) * 28f);
		float num8 = 0f;
		for (int i = 0; i < num3; i++)
		{
			InventoryRow r = RowOf(inventory, i);
			if (_slotOf[i] != r.Slot)
			{
				_slotOf[i] = r.Slot;
				_clip[i] = (_reserve[i] = (_percent[i] = int.MinValue));
				_height[i] = (r.Selected ? num4 : num5);
			}
			float num9 = (r.Selected ? num4 : num5);
			_height[i] = (_primed ? (_height[i] + (num9 - _height[i]) * num7) : num9);
			num8 += _height[i] + ((i > 0) ? num6 : 0f);
			Track(i, in r, now);
		}
		_primed = true;
		_count = num3;
		bool carrying = inventory.Carrying;
		_carryHeight = (carrying ? (44f * num2) : 0f);
		_titleHeight = ((Show(Title).Length > 0) ? (24f * num2) : 0f);
		_total = _titleHeight + _carryHeight + ((carrying && num3 > 0) ? num6 : 0f) + num8;
		hud.SetDrawn(CardWidth * num2, _total);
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
		GameInventory inventory = UIKit.Inventory;
		int num = Math.Min(_count, Math.Min(inventory.Count, 12));
		float num2 = RowHeight * unit;
		float num3 = CardHeight * unit;
		float num4 = RowGap * unit;
		string text = Show(Title);
		bool num5 = inventory.Carrying && _carryHeight > 0f;
		float carryHeight = _carryHeight;
		float titleHeight = _titleHeight;
		float total = _total;
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		int item2 = tuple.Y;
		float num6 = ScreenMath.Span(item, CardWidth * unit) + CardWidth * unit;
		float num7 = ScreenMath.Span(item2, total) + total;
		if (text.Length > 0)
		{
			float num8 = _canvas.Text(text, num6, num7 - 8f * unit, 14f, UIKitColors.Faded(UIKitColors.Cockpit, 0.7f), HudAlign.Right);
			float num9 = RowWidth * unit - num8 - 10f * unit;
			if (num9 > 0f)
			{
				_canvas.Rect(num6 - num8 - 10f * unit - num9 / 2f, num7 - 8f * unit, num9, unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.15f));
			}
			num7 -= titleHeight;
		}
		if (num5)
		{
			float num10 = CardWidth * unit;
			float num11 = num7 - carryHeight / 2f;
			_canvas.Plate(num6 - num10 / 2f, num11, num10, carryHeight, 12f * unit, UIKitColors.Faded(UIKitColors.Plate, 0.62f));
			_canvas.Frame(num6 - num10 / 2f, num11, num10, carryHeight, 12f * unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.45f));
			_canvas.Rect(num6 - 1.5f * unit, num11, 3f * unit, carryHeight - 12f * unit, Accent);
			_canvas.Text(UIKit.Kit.Text("loadout.carrying"), num6 - num10 + 14f * unit, num11 + 9f * unit, 14f, Accent);
			_canvas.Text(inventory.CarryName, num6 - 14f * unit, num11 - 6f * unit, 21f, UIKitColors.Faded(UIKitColors.Cockpit, 0.95f), HudAlign.Right, bold: true);
			num7 -= carryHeight + ((num > 0) ? num4 : 0f);
		}
		for (int i = 0; i < num; i++)
		{
			InventoryRow r = RowOf(inventory, i);
			float num12 = _height[i];
			float cy = num7 - num12 / 2f;
			float num13 = Ease.Clamp01((num12 - num2) / Math.Max(1f, num3 - num2));
			if (num13 > 0.5f)
			{
				Card(i, in r, num6, cy, num12, num13, now, unit);
			}
			else
			{
				Compact(i, in r, num6, cy, num12, now, unit, inventory);
			}
			num7 -= num12 + num4;
		}
		_canvas.End();
	}

	private InventoryRow RowOf(GameInventory inventory, int i)
	{
		InventoryRow result = inventory.Row(i);
		LoadoutAmmo? loadoutAmmo = AmmoSource?.Invoke(result.Slot);
		if (loadoutAmmo.HasValue)
		{
			LoadoutAmmo ammo = loadoutAmmo.GetValueOrDefault();
			return result.WithAmmo(in ammo);
		}
		return result;
	}

	private void Track(int i, in InventoryRow r, float now)
	{
		int clip = r.Clip;
		int reserve = r.Reserve;
		int num = ((r.ReserveRel >= 0f) ? ((int)MathF.Round(r.ReserveRel * 100f)) : (-1));
		if (clip != _clip[i] || reserve != _reserve[i])
		{
			if (_reserve[i] != int.MinValue && reserve > _reserve[i])
			{
				_flashAt[i] = now;
			}
			_clipText[i] = ((clip >= 0) ? NumberText.Tabular(NumberText.Count(clip)) : "");
			_reserveText[i] = ((reserve >= 0) ? ("/" + NumberText.Tabular(NumberText.Count(reserve))) : "");
			string[] pairText = _pairText;
			InventorySlot slot = r.Slot;
			bool flag = (((uint)((int)slot - 5) <= (uint)InventorySlot.GearSpecial || slot == InventorySlot.Pickup) ? true : false);
			pairText[i] = ((!flag) ? ((clip >= 0 && reserve >= 0) ? NumberText.Tabular(NumberText.Count(clip) + " | " + NumberText.Count(reserve)) : ((clip >= 0) ? NumberText.Tabular(NumberText.Count(clip)) : ((reserve >= 0) ? NumberText.Tabular(NumberText.Count(reserve)) : ""))) : ((reserve >= 0) ? ("×" + NumberText.Count(reserve)) : ((clip >= 0) ? ("×" + NumberText.Count(clip)) : "")));
			_clip[i] = clip;
			_reserve[i] = reserve;
		}
		if (num != _percent[i])
		{
			_percentText[i] = ((num >= 0) ? (NumberText.Count(num) + "%") : "");
			_percent[i] = num;
		}
		if (r.ClipSize > 0 && r.Clip >= 0 && !r.Infinite && r.Clip == 0)
		{
			if (_emptySince[i] < 0f)
			{
				_emptySince[i] = now;
			}
		}
		else
		{
			_emptySince[i] = -1f;
		}
	}

	private void Card(int i, in InventoryRow r, float right, float cy, float h, float open, float now, float u)
	{
		float num = CardWidth * u;
		float x = right - num / 2f;
		_canvas.Plate(x, cy, num, h, 14f * u, UIKitColors.Faded(UIKitColors.Plate, 0.62f * open));
		_canvas.Frame(x, cy, num, h, 14f * u, UIKitColors.Faded(UIKitColors.Cockpit, 0.45f * open));
		_canvas.Rect(right - 1.5f * u, cy, 3f * u, h - 16f * u, UIKitColors.Faded(Accent, open));
		float num2 = cy + h / 2f;
		int slot = (int)r.Slot;
		bool num3 = (uint)slot < 16u && (_markIcon[slot] != null || _markKind[slot] != null);
		string text = (KindLabels ? Kind(in r, slot) : "");
		if (text.Length > 0 && !string.Equals(text, r.Name, StringComparison.OrdinalIgnoreCase))
		{
			_canvas.Text(text, right - num + 14f * u, num2 - 15f * u, 14f, UIKitColors.Faded(Accent, open));
		}
		float num4 = right - 14f * u;
		if (((uint)slot >= 16u || !_locked[slot]) && r.Key.Length > 0)
		{
			float num5 = KeyCap.Width(_canvas, r.Key);
			KeyCap.Draw(_canvas, num4 - num5 / 2f, num2 - 18f * u, num5, 22f * u, r.Key, UIKitColors.Faded(Accent, 0.9f * open), UIKitColors.Faded(UIKitColors.Bright, open), 0f, default(Color));
			num4 -= num5 + 10f * u;
		}
		float num6 = _canvas.Text(r.Name, num4, num2 - 18f * u, 21f, UIKitColors.Faded(UIKitColors.Cockpit, open), HudAlign.Right, bold: true);
		if (num3 && _markIcon[slot] != null)
		{
			_canvas.Icon(_markIcon[slot], num4 - num6 - 16f * u, num2 - 18f * u, 22f * u, 22f * u, UIKitColors.Faded(Accent, open));
		}
		float num7 = cy - 4f * u;
		if (r.Icon != null)
		{
			Sprite sprite = IconSilhouette.Of(r.Icon);
			if ((object)sprite != null)
			{
				_canvas.Icon(sprite, right - num + 14f * u + 96f * u, num7 + 2f * u, 192f * u, 62f * u, UIKitColors.Faded(UIKitColors.Bright, open));
			}
		}
		float num8 = ((r.ClipSize > 0 && r.Clip >= 0) ? ((float)r.Clip / (float)r.ClipSize) : 1f);
		bool num9 = !r.Infinite && r.Clip >= 0 && r.ClipSize > 0 && num8 <= LowAt;
		float num10 = GaugeMath.CriticalAlpha(MeterPulse.FlashThenSteady, (_emptySince[i] < 0f) ? (-1f) : (now - _emptySince[i]), now);
		Color colour = (num9 ? UIKitColors.Faded(UIKitColors.Red, 0.95f * open * num10) : UIKitColors.Faded(UIKitColors.Cockpit, 0.95f * open));
		float num11 = right - 14f * u;
		if (r.Infinite)
		{
			_canvas.Text("∞", num11, num7, 54f, colour, HudAlign.Right, bold: true);
		}
		else if (r.Clip >= 0)
		{
			float num12 = ((_reserveText[i].Length > 0) ? _canvas.Text(_reserveText[i], num11, num7 - 10f * u, 20f, UIKitColors.Faded(UIKitColors.Cockpit, 0.72f * open), HudAlign.Right) : 0f);
			if (num12 > 0f)
			{
				_canvas.Text(UIKit.Kit.Text("loadout.reserve"), num11, num7 + 12f * u, 14f, UIKitColors.Faded(UIKitColors.Cockpit, 0.6f * open), HudAlign.Right);
			}
			_canvas.Text(_clipText[i], num11 - num12 - 6f * u, num7, 54f, colour, HudAlign.Right, bold: true);
		}
		else if (_pairText[i].Length > 0 || _percentText[i].Length > 0)
		{
			_canvas.Text((_pairText[i].Length > 0) ? _pairText[i] : _percentText[i], num11, num7, 34f, colour, HudAlign.Right, bold: true);
		}
		float num13 = cy - h / 2f;
		float num14 = right - num + 14f * u;
		float num15 = num - 28f * u;
		float totalRel = r.TotalRel;
		if (CellStrip && r.ClipSize > 0 && r.Clip >= 0)
		{
			int num16 = GaugeMath.ArcCells(r.ClipSize, 60);
			float num17 = num15 / (float)num16;
			int num18 = (int)MathF.Round(((totalRel >= 0f) ? totalRel : num8) * (float)num16);
			bool flag = !r.Infinite && ((totalRel >= 0f) ? totalRel : num8) <= LowAt;
			for (int j = 0; j < num16; j++)
			{
				Color colour2 = ((j < num18) ? (flag ? UIKitColors.Faded(UIKitColors.Red, 0.95f * open * num10) : UIKitColors.Faded(UIKitColors.Cockpit, 0.86f * open)) : UIKitColors.Faded(UIKitColors.Cockpit, 0.13f * open));
				_canvas.Rect(num14 + num17 * ((float)j + 0.5f), num13 + 16f * u, Math.Max(u, num17 - 2f * u), 5f * u, colour2);
			}
		}
		if (r.ReserveRel >= 0f)
		{
			float num19 = Ease.Clamp01(r.ReserveRel);
			_canvas.Rect(num14 + num15 / 2f, num13 + 9f * u, num15, 1.5f * u, UIKitColors.Faded(UIKitColors.Cockpit, 0.13f * open));
			if (num19 > 0f)
			{
				_canvas.Rect(num14 + num15 * num19 / 2f, num13 + 9f * u, num15 * num19, 1.5f * u, UIKitColors.Faded(UIKitColors.Cockpit, 0.62f * open));
			}
		}
	}

	private void Compact(int i, in InventoryRow r, float right, float cy, float h, float now, float u, GameInventory inventory)
	{
		float w = RowWidth * u;
		int slot = (int)r.Slot;
		bool flag = (uint)slot < 16u && _locked[slot];
		float num = (flag ? 0.3f : 0.92f);
		float num2 = now - _flashAt[i];
		float flash = ((num2 < 0.3f) ? (1f - num2 / 0.3f) : 0f);
		Color color = UIKitColors.Faded(UIKitColors.Cockpit, num);
		CompactRow.Plate(_canvas, right, cy, w, h, flash, UIKitColors.Faded(UIKitColors.Cockpit, 0.6f * num));
		float num3 = ((!flag && r.Key.Length > 0) ? KeyCap.Width(_canvas, r.Key) : 0f);
		if (num3 > 0f)
		{
			KeyCap.Draw(_canvas, CompactRow.KeyCentre(right, num3, u), cy, num3, 20f * u, r.Key, UIKitColors.Line, color, 0f, default(Color));
		}
		float num4 = CompactRow.ValueLeft(right, w, u);
		float num5 = 64f * u;
		float y = cy - h / 2f + 5f * u;
		float num6 = num4;
		switch (r.Slot)
		{
		case InventorySlot.GearMelee:
			if (r.Stamina >= 0f && r.Stamina < 0.999f)
			{
				Bar(num4, cy, num5, 2f * u, r.Stamina, color);
				num6 = num4 + num5;
			}
			break;
		case InventorySlot.GearClass:
			if (r.Infinite)
			{
				num6 = num4 + _canvas.Text("∞", num4, cy, 16f, color, HudAlign.Left, bold: true);
			}
			else if (_percentText[i].Length > 0)
			{
				num6 = num4 + Math.Max(num5, _canvas.Text(_percentText[i], num4, cy + 3f * u, 16f, color, HudAlign.Left, bold: true));
				Bar(num4, y, num5, 2f * u, r.ReserveRel, color);
			}
			break;
		case InventorySlot.ResourcePack:
		{
			float value = Ease.Clamp01(r.ReserveRel);
			for (int j = 0; j < 5; j++)
			{
				float num7 = GaugeMath.Segment(value, j, 5);
				_canvas.Skew(num4 + (float)j * 11f * u + 4.5f * u, cy, 9f * u, 10f * u, 3f * u, (num7 > 0.5f) ? color : UIKitColors.Faded(UIKitColors.Cockpit, 0.13f));
			}
			num6 = num4 + 55f * u;
			if (_percentText[i].Length > 0)
			{
				num6 = num4 + 58f * u + _canvas.Text(_percentText[i], num4 + 58f * u, cy, 16f, color, HudAlign.Left, bold: true);
			}
			break;
		}
		default:
			if (r.Infinite)
			{
				num6 = num4 + _canvas.Text("∞", num4, cy, 16f, color, HudAlign.Left, bold: true);
			}
			else if (_pairText[i].Length > 0)
			{
				num6 = num4 + _canvas.Text(_pairText[i], num4, cy + 3f * u, 16f, color, HudAlign.Left, bold: true);
				bool flag2 = r.ReserveRel >= 0f;
				if (flag2)
				{
					InventorySlot slot2 = r.Slot;
					bool flag3 = (uint)((int)slot2 - 1) <= (uint)InventorySlot.GearStandard;
					flag2 = flag3;
				}
				if (flag2)
				{
					Bar(num4, y, num5, 2f * u, r.ReserveRel, color);
					num6 = Math.Max(num6, num4 + num5);
				}
			}
			break;
		case InventorySlot.HackingTool:
			break;
		}
		float num8 = CompactRow.NameRight(right, num3, u);
		float num9 = _canvas.Text(r.Name, num8, cy, 16f, color, HudAlign.Right);
		num8 -= num9 + 6f * u;
		if ((uint)slot < 16u && _markIcon[slot] != null)
		{
			_canvas.Icon(_markIcon[slot], num8 - 8f * u, cy, 16f * u, 16f * u, UIKitColors.Faded(Accent, (flag ? 0.4f : 1f) * 0.9f));
			num8 -= 20f * u;
		}
		string text = (KindLabels ? Kind(in r, slot) : "");
		if (text.Length > 0 && !string.Equals(text, r.Name, StringComparison.OrdinalIgnoreCase) && num8 - _canvas.TextWidth(text, 14f) >= num6 + 10f * u)
		{
			_canvas.Text(text, num8, cy, 14f, UIKitColors.Faded(UIKitColors.Cockpit, 0.78f * (flag ? 0.4f : 1f)), HudAlign.Right);
		}
	}

	private string Kind(in InventoryRow r, int slot)
	{
		if ((uint)slot < 16u && _markKind[slot] != null)
		{
			return Show(_markKind[slot]);
		}
		return r.Kind;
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

	private void TickLook(HudElement hud, HudLook look, float now)
	{
		HudCanvas canvas = _canvas;
		if (!GameHudSettings.Show(HudPart.Inventory))
		{
			LookListBottom = 0f;
			canvas.End();
			return;
		}
		look = look.Scaled(GameHudSettings.Scale(HudPart.Inventory));
		HudLookDraw.Begin(canvas, look);
		float num = HudLookDraw.Stage(canvas, look);
		GameInventory inventory = UIKit.Inventory;
		int num2 = Math.Min(inventory.Count, 12);
		(float Left, float Right, float Top, float Bottom) tuple = HudLookDraw.Screen(hud);
		float item = tuple.Right;
		float item2 = tuple.Top;
		float num3 = item - 80f * num;
		float num4 = item2 - 44f * num;
		float num5 = num4;
		bool num6 = look.Panel == HudPanelStyle.Bare;
		bool flag = look.Bar == HudBarStyle.Hatched;
		float num7 = (num6 ? 24f : (flag ? 28f : 30f)) * num;
		float num8 = (num6 ? 7f : (flag ? 3f : 4f)) * num;
		float reloadProgress = inventory.ReloadProgress;
		int num9 = -1;
		for (int i = 0; i < num2; i++)
		{
			if (num9 >= 0)
			{
				break;
			}
			if (inventory.Row(i).Selected)
			{
				num9 = i;
			}
		}
		if (num9 >= 0)
		{
			float num10 = HeldHeight(look, num, reloadProgress >= 0f);
			HudLook look2 = look;
			InventoryRow r = RowOf(inventory, num9);
			Held(canvas, look2, in r, num3, num4, num10, num, reloadProgress);
			num4 -= num10 + num8;
		}
		for (int j = 0; j < num2; j++)
		{
			if (j != num9)
			{
				float num11 = num4;
				HudLook look3 = look;
				InventoryRow r = RowOf(inventory, j);
				num4 = num11 - (Row(canvas, look3, in r, num3, num4, num7, num) + num8);
			}
		}
		if (look.EdgeRule > 0f && num2 > 0)
		{
			float num12 = num5 - num4;
			canvas.Rect(num3 + look.EdgeRule * num, num5 - num12 / 2f, canvas.Unit, num12, HudLookDraw.Faded(look.Text, 0.3f));
		}
		if (inventory.SentryAmmo >= 0f)
		{
			Sprite sprite = null;
			for (int k = 0; k < num2; k++)
			{
				if (!(sprite == null))
				{
					break;
				}
				if (inventory.Row(k).Slot == InventorySlot.GearClass)
				{
					sprite = inventory.Row(k).Icon;
				}
			}
			string value = look.Percent((int)MathF.Round(inventory.SentryAmmo * 100f));
			Extra(canvas, look, num3, num4 - num7 / 2f, num7, num, (sprite != null) ? IconSilhouette.Of(sprite) : null, 44f, look.Tool, UIKit.Kit.Text("loadout.sentry"), value, "", _ammoIcon.Get(look));
			num4 -= num7 + num8;
		}
		if (inventory.Carrying)
		{
			Extra(canvas, look, num3, num4 - num7 / 2f, num7, num, _carryIcon.Get(look), 22f, look.Objective, inventory.CarryName, UIKit.Kit.Text("loadout.drop"), inventory.CarryDropKey, null);
			num4 -= num7 + num8;
		}
		LookListBottom = (item2 - num4) / canvas.Unit;
		canvas.Alpha = 1f;
		canvas.End();
	}

	private static float HeldHeight(HudLook look, float s, bool reloading)
	{
		bool flag = look.Panel == HudPanelStyle.Bare;
		bool flag2 = look.Bar == HudBarStyle.Hatched;
		float num = (flag ? 66f : (flag2 ? 40f : 36f));
		float hero = look.Hero;
		float num2 = (flag2 ? 12f : (flag ? 3f : 7f));
		return ((flag ? 4f : (flag2 ? 18f : 20f)) + num + 2f + hero + (flag ? 10f : 7f) + num2 + (reloading ? (6f + ReloadHeight(look)) : 0f)) * s;
	}

	private static float ReloadHeight(HudLook look)
	{
		if (look.Panel != HudPanelStyle.Bare)
		{
			if (look.Bar != HudBarStyle.Hatched)
			{
				return 4f;
			}
			return 3f;
		}
		return 1f;
	}

	private static void Extra(HudCanvas c, HudLook look, float right, float cy, float h, float s, Sprite? icon, float iconWidth, Color tint, string label, string value, string key, Sprite? valueIcon)
	{
		bool flag = look.Panel == HudPanelStyle.Bare;
		float num = look.ExtraWidth * s;
		if (!flag)
		{
			c.Plate(right - num / 2f, cy, num, h, 0f, look.PlateLight);
		}
		else
		{
			c.Rect(right - num / 2f, cy - h / 2f, num, c.Unit, look.Line);
		}
		float num2 = look.Body * look.Scale;
		float num3 = right - num + (flag ? 0f : 10f) * s;
		if (icon != null)
		{
			c.Icon(icon, num3 + iconWidth * s / 2f, cy, iconWidth * s, h - 6f * s, tint);
			num3 += (iconWidth + 8f) * s;
		}
		float num4 = right - (flag ? 0f : 12f) * s;
		if (value.Length > 0)
		{
			num4 -= c.Text(value, num4, cy, num2, look.Text, HudAlign.Right, look.BoldFigures);
		}
		if (valueIcon != null)
		{
			c.Icon(valueIcon, num4 - 13f * s, cy, 18f * s, 18f * s, look.Dim);
			num4 -= 22f * s;
		}
		if (key.Length > 0)
		{
			float num5 = 20f * s;
			float num6 = ((look.Keys == HudKeyStyle.Outline) ? Math.Max(num5, c.TextWidth(key, look.Meta * look.Scale, bold: true) + 8f * s) : HudLookDraw.Key(c, look, key, 0f, 0f, num5, s, selected: false, measureOnly: true));
			HudLookDraw.LightKey(c, look, key, num4 - 4f * s - num6 / 2f, cy, num5, s, look.Meta * look.Scale);
			num4 -= num6 + 4f * s;
		}
		HudLookDraw.Font(c, look, look.Label);
		float px = (flag ? (look.Meta * look.Scale) : num2);
		float num7 = num4 - 8f * s - num3;
		if (num7 > 10f * s)
		{
			c.Text(c.FitText(label, px, bold: false, num7), num3, cy, px, look.Dim);
		}
		HudLookDraw.Font(c, look, look.Face);
	}

	private float Row(HudCanvas c, HudLook look, in InventoryRow r, float right, float top, float h, float s)
	{
		bool flag = look.Panel == HudPanelStyle.Bare;
		float num = h;
		float num2 = look.SlotWidth * s;
		float num3 = right - num2;
		float num4 = look.Body * look.Scale;
		int slot = (int)r.Slot;
		bool flag2 = (uint)slot < 16u && _locked[slot];
		float num5 = num3 + (flag ? 0f : 8f) * s;
		float num6 = num5;
		if (!flag2 && r.Key.Length > 0)
		{
			num5 += HudLookDraw.Key(c, look, r.Key, 0f, 0f, 20f * s, s, selected: false, measureOnly: true) + 8f * s;
		}
		float num7 = (flag ? 44f : 60f) * s;
		bool flag3 = r.Slot == InventorySlot.ResourcePack || (r.Icon != null && IconSilhouette.Of(r.Icon) != null);
		float num8 = num5;
		if (flag3)
		{
			num5 += num7 + 8f * s;
		}
		string text = Value(look, in r);
		float num9 = ((text.Length > 0) ? c.TextWidth(text, num4, look.BoldFigures) : 0f);
		string text2 = ((r.Kind.Length > 0) ? r.Kind : r.Name);
		HudLookDraw.Font(c, look, look.Label);
		float num10 = right - (flag ? 0f : 12f) * s - num9 - 8f * s - num5;
		float num11 = (flag ? (look.Meta * look.Scale) : num4);
		int num12 = 1;
		if (num10 > 10f * s && c.TextWidth(text2, num11) > num10)
		{
			if ((object)text2 != _wrappedName || num10 != _wrappedRoom || num11 != _wrappedPx)
			{
				_wrappedName = text2;
				_wrappedRoom = num10;
				_wrappedPx = num11;
				_nameLines.Clear();
				c.Wrap(text2, num11, bold: false, num10, _nameLines);
			}
			num12 = Math.Max(1, _nameLines.Count);
		}
		float num13 = num11 * 1.2f;
		h = Math.Max(h, (float)num12 * num13 + 6f * s);
		float num14 = top - h / 2f;
		if (!flag)
		{
			c.Plate(right - num2 / 2f, num14, num2, h, 0f, look.PlateLight);
		}
		else
		{
			c.Rect(right - num2 / 2f, num14 - h / 2f, num2, c.Unit, look.Line);
		}
		if (num10 > 10f * s)
		{
			if (num12 == 1)
			{
				c.Text(text2, num5, num14, num11, look.Dim);
			}
			else
			{
				for (int i = 0; i < num12; i++)
				{
					c.Text(_nameLines[i], num5, num14 + (float)(num12 - 1) * num13 / 2f - (float)i * num13, num11, look.Dim);
				}
			}
		}
		HudLookDraw.Font(c, look, look.Face);
		if (!flag2 && r.Key.Length > 0)
		{
			HudLookDraw.Key(c, look, r.Key, num6 + 10f * s, num14, 20f * s, s, selected: false);
		}
		if (r.Slot == InventorySlot.ResourcePack)
		{
			HudLookDraw.PackIcon(c, look, num8 + num7 / 2f, num14, num - 6f * s, PackKind());
		}
		else if (flag3)
		{
			c.Icon(IconSilhouette.Of(r.Icon), num8 + num7 / 2f, num14, num7, num - 6f * s, look.Text);
		}
		if (text.Length > 0)
		{
			c.Text(text, right - (flag ? 0f : 12f) * s, num14, num4, KindColour(look, r.Slot), HudAlign.Right, look.BoldFigures);
		}
		return h;
	}

	private void Held(HudCanvas c, HudLook look, in InventoryRow r, float right, float top, float h, float s, float reload)
	{
		bool flag = look.Panel == HudPanelStyle.Bare;
		bool flag2 = look.Bar == HudBarStyle.Hatched;
		float num = look.HeldWidth * s;
		float num2 = right - num;
		HudLookDraw.Panel(c, look, num2, top, num, h, s, system: true);
		float num3 = (flag ? 0f : 14f) * s;
		float num4 = (flag ? 0f : (flag2 ? 8f : 9f)) * s;
		float px = look.Body * look.Scale;
		float num5 = look.Hero * look.Scale;
		float px2 = look.Em * look.Scale;
		Sprite sprite = ((r.Icon != null) ? IconSilhouette.Of(r.Icon) : null);
		float num8;
		if (flag)
		{
			if (r.Slot == InventorySlot.ResourcePack)
			{
				HudLookDraw.PackIcon(c, look, right - 20f * s, top - 20f * s, 40f * s, PackKind());
			}
			else if (sprite != null)
			{
				c.Icon(sprite, right - 80f * s, top - 20f * s, 160f * s, 40f * s, look.Text);
			}
			float num6 = top - 44f * s - 11f * s;
			float num7 = ((r.Key.Length > 0) ? HudLookDraw.Key(c, look, r.Key, 0f, 0f, 20f * s, s, selected: true, measureOnly: true) : 0f);
			if (num7 > 0f)
			{
				HudLookDraw.Key(c, look, r.Key, right - num7 / 2f, num6, 20f * s, s, selected: true);
			}
			HudLookDraw.Font(c, look, look.Label);
			float x = right - num7 - 9f * s;
			c.Text(c.FitText(r.Name, px, bold: true, num - num7 - 9f * s), x, num6, px, look.Text, HudAlign.Right, bold: true);
			HudLookDraw.Font(c, look, look.Face);
			num8 = num6 - 11f * s - 2f * s;
		}
		else
		{
			float y = top - num4 - (flag2 ? 20f : 18f) * s;
			float num9 = num2 + num3;
			if (r.Key.Length > 0)
			{
				num9 += HudLookDraw.Key(c, look, r.Key, num9 + 10f * s, y, 20f * s, s, selected: true) + 10f * s;
			}
			float num10 = 80f * s;
			float num11 = (flag2 ? 40f : 44f) * s;
			if (r.Slot == InventorySlot.ResourcePack)
			{
				HudLookDraw.PackIcon(c, look, right - num3 - num11 / 2f, y, num11, PackKind());
			}
			else if (sprite != null)
			{
				c.Icon(sprite, right - num3 - num10 / 2f, y, num10, num11, look.Text);
			}
			c.Text(c.FitText(r.Name, px, bold: true, right - num3 - num10 - 10f * s - num9), num9, y, px, look.Text, HudAlign.Left, bold: true);
			num8 = top - num4 - (flag2 ? 40f : 36f) * s - 2f * s;
		}
		float num12 = Share(in r);
		Color colour = ((!(num12 >= 0f) || !(num12 < 0.2f)) ? look.Text : (flag ? look.Danger : look.Warn));
		string text = Big(look, in r);
		float num13 = num8 - num5 / 2f;
		string text2 = ((r.Clip >= 0 && r.Reserve >= 0 && !r.Infinite) ? look.Figure(r.Reserve) : "");
		Sprite sprite2 = _ammoIcon.Get(look);
		if (flag)
		{
			float num14 = right;
			if (text2.Length > 0)
			{
				num14 -= c.Text(text2, num14, num13 - num5 * 0.18f, px2, look.Text, HudAlign.Right) + 4f * s;
				if (sprite2 != null)
				{
					c.Icon(sprite2, num14 - 9f * s, num13 - num5 * 0.18f, 18f * s, 18f * s, look.Dim);
					num14 -= 22f * s;
				}
				num14 -= 12f * s;
			}
			if (text.Length > 0)
			{
				c.Text(text, num14, num13, num5, colour, HudAlign.Right, look.BoldFigures);
			}
		}
		else
		{
			float num15 = num2 + num3;
			if (text.Length > 0)
			{
				num15 += c.Text(text, num15, num13, num5, colour, HudAlign.Left, look.BoldFigures) + 12f * s;
			}
			if (text2.Length > 0)
			{
				float y2 = num13 - num5 * 0.16f;
				if (flag2)
				{
					num15 += c.Text("×", num15, y2, look.Meta * look.Scale, HudLookDraw.Faded(look.Text, 0.7f));
				}
				else if (sprite2 != null)
				{
					c.Icon(sprite2, num15 + 9f * s, y2, 18f * s, 18f * s, look.Dim);
					num15 += 22f * s;
				}
				c.Text(text2, num15, y2, px2, flag2 ? look.Text : look.Dim, HudAlign.Left, bold: true);
			}
		}
		float num16 = num13 - num5 / 2f - (flag ? 10f : 7f) * s;
		float num17 = num - 2f * num3;
		if (reload >= 0f)
		{
			float num18 = ReloadHeight(look) * s;
			float y3 = num16 - (flag2 ? 12f : (flag ? 3f : 7f)) * s - 6f * s - num18 / 2f;
			c.Rect(num2 + num3 + num17 / 2f, y3, num17, num18, new Color(1f, 1f, 1f, 0.18f));
			if (reload > 0f)
			{
				c.Rect(num2 + num3 + num17 * reload / 2f, y3, num17 * reload, num18, (flag || flag2) ? look.Text : look.Accent);
			}
		}
		if (num12 < 0f)
		{
			return;
		}
		if (flag2)
		{
			int num19 = ((r.ClipSize > 0 && r.Clip >= 0) ? Math.Min(r.ClipSize, 30) : 10);
			float num20 = 4f * s;
			float num21 = 7f * s;
			int num22 = (int)MathF.Round(num12 * (float)num19);
			for (int i = 0; i < num19 && num2 + num3 + (float)i * num21 + num20 <= right - num3; i++)
			{
				c.Rect(num2 + num3 + (float)i * num21 + num20 / 2f, num16 - 6f * s, num20, 12f * s, (i < num22) ? look.Text : HudLookDraw.Faded(look.Text, 0.16f));
			}
		}
		else
		{
			int cells = ((r.ClipSize > 0 && r.Clip >= 0) ? Math.Min(r.ClipSize, 30) : 10);
			float num23 = (flag ? 3f : 7f) * s;
			HudLookDraw.Bar(c, look, num2 + num3, num16 - num23 / 2f, num17, num23, num12, look.Text, fromRight: false, cells, s);
		}
	}

	private static float Share(in InventoryRow r)
	{
		if (r.Slot == InventorySlot.GearMelee)
		{
			return r.Stamina;
		}
		if (r.Infinite)
		{
			return 1f;
		}
		if (r.ClipSize > 0 && r.Clip >= 0)
		{
			return Ease.Clamp01((float)r.Clip / (float)r.ClipSize);
		}
		if (!(r.ReserveRel >= 0f))
		{
			return -1f;
		}
		return Ease.Clamp01(r.ReserveRel);
	}

	private static string Big(HudLook look, in InventoryRow r)
	{
		if (r.Slot == InventorySlot.GearMelee)
		{
			return "";
		}
		if (r.Infinite)
		{
			return "∞";
		}
		InventorySlot slot = r.Slot;
		if (((uint)((int)slot - 5) <= (uint)InventorySlot.GearSpecial || slot == InventorySlot.Pickup) ? true : false)
		{
			if (r.Reserve < 0)
			{
				if (r.Clip < 0)
				{
					return "";
				}
				return look.Times(r.Clip);
			}
			return look.Times(r.Reserve);
		}
		if (r.Clip >= 0)
		{
			return look.Figure(r.Clip);
		}
		if (r.ReserveRel >= 0f)
		{
			return look.Percent((int)MathF.Round(r.ReserveRel * 100f));
		}
		return "";
	}

	private static string Value(HudLook look, in InventoryRow r)
	{
		if (r.Slot == InventorySlot.GearMelee)
		{
			return "–";
		}
		if (r.Infinite)
		{
			return "∞";
		}
		switch (r.Slot)
		{
		case InventorySlot.GearClass:
		case InventorySlot.ResourcePack:
			if (!(r.ReserveRel >= 0f))
			{
				return "";
			}
			return look.Percent((int)MathF.Round(r.ReserveRel * 100f));
		case InventorySlot.Consumable:
		case InventorySlot.ConsumableHeavy:
		case InventorySlot.InPocket:
		case InventorySlot.Pickup:
			if (r.Reserve < 0)
			{
				if (r.Clip < 0)
				{
					return "";
				}
				return look.Times(r.Clip);
			}
			return look.Times(r.Reserve);
		default:
			if (r.Reserve < 0)
			{
				if (r.Clip < 0)
				{
					return "";
				}
				return look.Figure(r.Clip);
			}
			return look.Figure(r.Reserve);
		}
	}

	private static Color KindColour(HudLook look, InventorySlot slot)
	{
		switch (slot)
		{
		case InventorySlot.GearClass:
			return look.Tool;
		case InventorySlot.GearStandard:
		case InventorySlot.GearSpecial:
			return look.Dim;
		default:
			return look.Text;
		}
	}

	private ResourcePackKind PackKind()
	{
		int version = UIKit.Inventory.Version;
		if (version != _packVersion)
		{
			_packVersion = version;
			_packKind = ReadPackKind();
		}
		return _packKind;
	}

	private static ResourcePackKind ReadPackKind()
	{
		try
		{
			PlayerBackpack localBackpack = PlayerBackpackManager.LocalBackpack;
			if (localBackpack != null && localBackpack.TryGetBackpackItem(InventorySlot.ResourcePack, out var backpackItem))
			{
				ResourcePackFirstPerson resourcePackFirstPerson = backpackItem?.Instance?.TryCast<ResourcePackFirstPerson>();
				if ((object)resourcePackFirstPerson != null)
				{
					return TeammateGearReading.KindOf(resourcePackFirstPerson.m_packType);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-loadout-pack-kind-unreadable", "The held resource pack's kind could not be read; it is drawn without its icon: " + ex);
		}
		return ResourcePackKind.None;
	}
}
