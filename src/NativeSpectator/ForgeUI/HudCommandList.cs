using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudCommandList : HudWidget
{
	private static readonly Color PlateDark = new Color(0.039f, 0.051f, 0.063f, 1f);

	private const string SecondsUnit = "<space=0.1em><size=62%><color=#D9F2FAB3>s</color></size>";

	private const float LiveDim = 0.36f;

	private const float ReadyBlock = 3f;

	private const float KeyCut = 6f;

	private const float Glyph = 12f;

	private const float HintPx = 14f;

	private const float TitlePx = 13f;

	private const float KeyGap = 7f;

	private const float WideGap = 15f;

	private const int MaxObstacles = 48;

	private readonly int _maxItems;

	private readonly int _maxSteps;

	private readonly CommandMotion _motion;

	private readonly string[] _upper;

	private readonly string[] _meta;

	private readonly CommandItem?[] _upperOf;

	private readonly int[] _metaUses;

	private readonly int[] _metaSeconds;

	private readonly HudBox[] _obstacles = new HudBox[48];

	private HudCanvas? _canvas;

	private GameHudHide? _glass;

	private CommandListMode _mode;

	private IReadOnlyList<CommandItem> _items = Array.Empty<CommandItem>();

	private IReadOnlyList<ArrowDirection> _typed = Array.Empty<ArrowDirection>();

	private CommandItem? _held;

	private string? _noticeText;

	private float _noticeUntil;

	private IReadOnlyList<CommandItem>? _measuredFor;

	private int _measuredLanguage = -1;

	private int _measuredScreen = -1;

	private int _measuredGeneration = -1;

	private float _nameIdle;

	private float _nameTable;

	private int _longest;

	private HintPart[] _hintParts = Array.Empty<HintPart>();

	private string[] _hintWords = Array.Empty<string>();

	private int _hintLanguage = -1;

	private bool _hintDirty = true;

	private bool _placed;

	private float _right;

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public UIText Title { get; }

	public UIText HeldTitle { get; }

	public UIText HeldLabel { get; }

	internal GameHudHide? Glass
	{
		set
		{
			_glass = value;
		}
	}

	internal HudCommandList(UIText title, UIText heldTitle, UIText heldLabel, int maxItems, int maxSteps)
	{
		Title = title;
		HeldTitle = heldTitle;
		HeldLabel = heldLabel;
		_maxItems = maxItems;
		_maxSteps = maxSteps;
		_motion = new CommandMotion(maxItems);
		_upper = new string[maxItems];
		_meta = new string[maxItems];
		_upperOf = new CommandItem[maxItems];
		_metaUses = new int[maxItems];
		_metaSeconds = new int[maxItems];
		for (int i = 0; i < maxItems; i++)
		{
			_upper[i] = (_meta[i] = "");
			_metaUses[i] = (_metaSeconds[i] = int.MinValue);
		}
	}

	public void SetHint(params HintPart[] parts)
	{
		_hintParts = ((parts == null) ? Array.Empty<HintPart>() : ((HintPart[])parts.Clone()));
		_hintDirty = true;
	}

	public void Show(CommandListMode mode, IReadOnlyList<CommandItem> items, IReadOnlyList<ArrowDirection> typed, CommandItem? held)
	{
		_mode = mode;
		_items = items ?? throw new ArgumentNullException("items");
		_typed = typed ?? throw new ArgumentNullException("typed");
		_held = held;
		ExpireNotice(Frame.GameTime);
		if (items.Count == 0 && _noticeText == null)
		{
			Hide();
		}
		else
		{
			Up();
		}
	}

	public void Notify(string text, float seconds)
	{
		if (!string.IsNullOrEmpty(text) && !(seconds <= 0f))
		{
			_noticeText = text;
			_noticeUntil = Frame.GameTime + seconds;
			Up();
		}
	}

	public void Hide()
	{
		base.Visible = false;
		_placed = false;
		_motion.Reset();
		GameHudHide glass = _glass;
		if (glass != null && glass.Active)
		{
			glass.Active = false;
		}
	}

	private void Up()
	{
		if (!base.Visible)
		{
			base.Visible = true;
			_placed = false;
			_motion.Reset();
		}
		GameHudHide glass = _glass;
		if (glass != null && !glass.Active && GameHud.CanHold(out string _))
		{
			glass.Active = true;
		}
	}

	private void ExpireNotice(float now)
	{
		if (_noticeText != null && now >= _noticeUntil)
		{
			_noticeText = null;
		}
	}

	internal override void Build(HudElement hud)
	{
		hud.Effects = false;
		_canvas = new HudCanvas(hud);
		_placed = false;
		_motion.Reset();
		_measuredFor = null;
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		HudCanvas canvas = _canvas;
		if (canvas == null)
		{
			return;
		}
		ExpireNotice(now);
		IReadOnlyList<CommandItem> items = _items;
		if (items.Count == 0 && _noticeText == null)
		{
			Hide();
		}
		else if (canvas.Begin())
		{
			float unit = canvas.Unit;
			int count = Math.Min(items.Count, _maxItems);
			Measure(hud, canvas, items, count, unit);
			CommandListMode mode = _mode;
			int num = ((mode == CommandListMode.Holding) ? IndexOf(items, count, _held) : (-1));
			float codes = ((mode == CommandListMode.Entering) ? CommandGeometry.Codes(_longest) : ((mode == CommandListMode.Holding && num >= 0) ? CommandGeometry.Codes(Math.Min(items[num].Code.Count, _maxSteps)) : 0f));
			string noticeText = _noticeText;
			_motion.Step(mode != CommandListMode.Idle, count, num, codes, noticeText != null, dt);
			float num2 = hud.HalfWidth / unit;
			float num3 = hud.HalfHeight / unit;
			float num4 = Plugin.HudSafeMargin / unit;
			int length = Obstacles(hud, unit);
			float num5 = CommandGeometry.Width(CommandGeometry.Codes(_longest), Math.Max(_nameIdle, _nameTable), 1f);
			float num6 = CommandDock.Right(_obstacles.AsSpan(0, length), num2 - num4, 0f - num3 + num4, num3 - num4, num5, CommandMotion.TallestHeight(count));
			_right = (_placed ? Ease.Damp(_right, num6, 18f, dt) : num6);
			if (Math.Abs(_right - num6) < 0.05f)
			{
				_right = num6;
			}
			CommandDock.Limits(_obstacles.AsSpan(0, length), _right - num5, _right, 0f - num3 + num4, num3 - num4, out var floor, out var ceiling, out var _, out var _);
			float height = _motion.Height;
			float num7 = CommandDock.Centre(height, floor, ceiling);
			float table = _motion.Table;
			float width = CommandGeometry.Width(_motion.Codes, _nameIdle + (_nameTable - _nameIdle) * table, table);
			float top = num7 + height / 2f;
			_placed = true;
			Draw(canvas, items, count, num, top, width, unit, mode, noticeText);
			canvas.End();
		}
	}

	private void Measure(HudElement hud, HudCanvas canvas, IReadOnlyList<CommandItem> items, int count, float u)
	{
		if (items == _measuredFor && _measuredLanguage == UITexts.Version && _measuredScreen == hud.ScreenVersion && _measuredGeneration == hud.Generation)
		{
			Hints();
			return;
		}
		_measuredFor = items;
		_measuredLanguage = UITexts.Version;
		_measuredScreen = hud.ScreenVersion;
		_measuredGeneration = hud.Generation;
		_nameIdle = (_nameTable = 0f);
		_longest = 1;
		for (int i = 0; i < count; i++)
		{
			string text = Upper(i, items[i]);
			_nameIdle = Math.Max(_nameIdle, canvas.TextWidth(text, 16f, bold: true) / u);
			_nameTable = Math.Max(_nameTable, canvas.TextWidth(text, 19f, bold: true) / u);
			_longest = Math.Max(_longest, Math.Min(items[i].Code.Count, _maxSteps));
		}
		_hintDirty = true;
		Hints();
	}

	private void Hints()
	{
		if (_hintDirty || _hintLanguage != UITexts.Version)
		{
			_hintDirty = false;
			_hintLanguage = UITexts.Version;
			if (_hintWords.Length != _hintParts.Length)
			{
				_hintWords = new string[_hintParts.Length];
			}
			for (int i = 0; i < _hintParts.Length; i++)
			{
				string text = Show(_hintParts[i].Text);
				_hintWords[i] = (_hintParts[i].IsKey ? text : text.ToUpperInvariant());
			}
		}
	}

	private static int IndexOf(IReadOnlyList<CommandItem> items, int count, CommandItem? item)
	{
		if (item == null)
		{
			return -1;
		}
		for (int i = 0; i < count; i++)
		{
			if (items[i] == item)
			{
				return i;
			}
		}
		return -1;
	}

	private int Obstacles(HudElement hud, float u)
	{
		int n = 0;
		float rootX = hud.Entry.RootX;
		float rootY = hud.Entry.RootY;
		HudScene scene = Hud.Scene;
		HudBox? weaponList = scene.WeaponList;
		if (weaponList.HasValue)
		{
			HudBox valueOrDefault = weaponList.GetValueOrDefault();
			if (!scene.WeaponListFree)
			{
				Add(ref n, valueOrDefault, rootX, rootY, u);
			}
		}
		weaponList = scene.Vitals;
		if (weaponList.HasValue)
		{
			HudBox valueOrDefault2 = weaponList.GetValueOrDefault();
			if (!scene.VitalsFree)
			{
				Add(ref n, valueOrDefault2, rootX, rootY, u);
			}
		}
		IReadOnlyList<HudElement> elements = Hud.Elements;
		for (int i = 0; i < elements.Count; i++)
		{
			if (n >= 48)
			{
				break;
			}
			HudElement hudElement = elements[i];
			if (hudElement != hud && hudElement.Entry.State == LayoutState.Placed)
			{
				Add(ref n, hudElement.Entry.Box, rootX, rootY, u);
			}
		}
		return n;
	}

	private void Add(ref int n, HudBox box, float rootX, float rootY, float u)
	{
		if (n < 48)
		{
			_obstacles[n] = new HudBox((box.Left - rootX) / u, (box.Bottom - rootY) / u, (box.Right - rootX) / u, (box.Top - rootY) / u);
			n++;
		}
	}

	private void Draw(HudCanvas c, IReadOnlyList<CommandItem> items, int count, int held, float top, float width, float u, CommandListMode mode, string? notice)
	{
		float table = _motion.Table;
		float right = _right;
		float num = right - width;
		float num2 = CommandGeometry.Row(table);
		float num3 = CommandGeometry.Gap(table);
		float namePx = CommandGeometry.NamePx(table);
		float cell = CommandGeometry.Cell(table);
		float codes = _motion.Codes;
		float num4 = top;
		if (table > 0.01f)
		{
			string text = Show((mode == CommandListMode.Holding) ? HeldTitle : Title);
			float num5 = top - 9f;
			float num6 = ((text.Length > 0) ? (c.Text(text, right * u, num5 * u, 13f, Faded(UIKitColors.Cockpit, 0.72f * table), HudAlign.Right, bold: true) / u) : 0f);
			float num7 = width - num6 - 14f;
			if (num7 > 0f)
			{
				c.Rect((num + num7 / 2f) * u, num5 * u, num7 * u, u, Faded(UIKitColors.Cockpit, 0.22f * table));
			}
			num4 -= 26f * table;
		}
		for (int i = 0; i < count; i++)
		{
			float num8 = _motion.Shown(i);
			if (!(num8 <= 0.001f))
			{
				float num9 = num2 * num8;
				float cy = num4 - num9 / 2f;
				Row(c, items[i], i, i == held, cy, num9, num8, num, right, width, codes, namePx, cell, table, mode, u);
				num4 -= (num2 + num3) * num8;
			}
		}
		float num10 = 28f * Math.Max(table, _motion.Note);
		if (num10 > 0.5f)
		{
			float num11 = num4 + num3 - num10 / 2f - 2f;
			if (notice != null)
			{
				c.Text(notice, right * u, num11 * u, 14f, Faded(UIKitColors.Orange, Math.Max(table, _motion.Note)), HudAlign.Right, bold: true);
			}
			else if (table > 0.01f)
			{
				HintLine(c, right, num11, table, u);
			}
		}
	}

	private void Row(HudCanvas c, CommandItem item, int index, bool armed, float cy, float h, float shown, float left, float right, float width, float codes, float namePx, float cell, float t, CommandListMode mode, float u)
	{
		CommandState state = item.State;
		bool ready = state.Ready;
		IReadOnlyList<ArrowDirection> typed = _typed;
		bool flag = mode != CommandListMode.Entering || CommandCode.StartsWith(item.Code, typed);
		bool flag2 = ready && flag;
		float num = ((mode == CommandListMode.Entering && !flag2) ? (1f - 0.64f * t) : 1f);
		float num2 = num * shown;
		float num3 = (left + right) / 2f;
		c.Plate(num3 * u, cy * u, width * u, h * u, 8f * u, Faded(PlateDark, 0.62f * shown));
		c.Frame(num3 * u, cy * u, width * u, h * u, 8f * u, Faded(UIKitColors.Cockpit, (ready ? 0.42f : 0.18f) * num2));
		float num4 = Ease.Clamp01((shown - 0.55f) / 0.45f) * num;
		if (num4 <= 0.01f)
		{
			return;
		}
		IReadOnlyList<ArrowDirection> code = item.Code;
		int num5 = Math.Min(code.Count, _maxSteps);
		if (codes > 0.5f)
		{
			float num6 = Ease.Clamp01(codes / Math.Max(1f, CommandGeometry.Codes(num5))) * num4 * t;
			for (int i = 0; i < num5; i++)
			{
				float num7 = left + 8f + (float)i * 30f + 13f;
				if (num7 + 13f > left + codes)
				{
					break;
				}
				bool flag3 = armed || (mode == CommandListMode.Entering && flag2 && i < typed.Count);
				bool flag4 = mode == CommandListMode.Entering && flag2 && i == typed.Count;
				float num8 = 26f * u;
				c.Plate(num7 * u, cy * u, num8, num8, 6f * u, flag3 ? Faded(UIKitColors.Orange, 0.95f * num6) : Faded(PlateDark, 0.7f * num6));
				c.Frame(num7 * u, cy * u, num8, num8, 6f * u, flag3 ? Faded(UIKitColors.Orange, num6) : Faded(UIKitColors.Cockpit, (flag4 ? 1f : 0.32f) * num6));
				if (flag4)
				{
					c.Frame(num7 * u, cy * u, num8 - 2f * u, num8 - 2f * u, 5f * u, Faded(UIKitColors.Cockpit, num6));
				}
				c.Sprite(UIKitSprites.ArrowGlyph(code[i]), num7 * u, cy * u, 12f * u, 12f * u, flag3 ? Faded(UIKitColors.OnAccent, num6) : Faded(UIKitColors.Cockpit, (flag4 ? 1f : 0.7f) * num6));
			}
		}
		float num9 = left + codes + 10f;
		c.Rect((num9 + 3f) * u, cy * u, 6f * u, 6f * u, Faded(item.Accent, num4));
		c.Text(Upper(index, item), (num9 + 6f + 8f) * u, cy * u, namePx, Faded(UIKitColors.Cockpit, ((ready || armed) ? 0.96f : 0.55f) * num4), HudAlign.Left, bold: true);
		float num10 = right - 3f - cell / 2f;
		float num11 = Math.Max(0f, h - 6f);
		c.Plate(num10 * u, cy * u, cell * u, num11 * u, 6f * u, Faded(UIKitColors.Plate, 0.9f * num4));
		if (armed || ready)
		{
			c.Frame(num10 * u, cy * u, cell * u, num11 * u, 6f * u, Faded(UIKitColors.Orange, 0.9f * num4));
			c.Rect((num10 - cell / 2f + 1.5f) * u, cy * u, 3f * u, Math.Max(0f, num11 - 4f) * u, Faded(UIKitColors.Orange, num4));
			float x = (num10 + 1.5f) * u;
			if (armed)
			{
				c.Text(Show(HeldLabel), x, cy * u, namePx - 4f, Faded(UIKitColors.Orange, num4), HudAlign.Centre, bold: true);
			}
			else
			{
				c.Text(Meta(index, state), x, cy * u, namePx + ((state.Uses < 0) ? 3f : 0f), Faded(UIKitColors.Bright, num4), HudAlign.Centre, bold: true);
			}
			return;
		}
		c.Frame(num10 * u, cy * u, cell * u, num11 * u, 6f * u, Faded(UIKitColors.Cockpit, 0.3f * num4));
		c.Text(Meta(index, state), num10 * u, cy * u, namePx, state.Empty ? Faded(UIKitColors.Red, 0.9f * num4) : Faded(UIKitColors.Cockpit, num4), HudAlign.Centre, bold: true);
		if (state.Cooling)
		{
			float num12 = left + 8f + 2f;
			float num13 = width - 16f - 4f;
			float num14 = cy - h / 2f + 2.5f;
			float num15 = Ease.Clamp01(item.CooldownProgress);
			c.Rect((num12 + num13 / 2f) * u, num14 * u, num13 * u, 2f * u, Faded(UIKitColors.Cockpit, 0.12f * num4));
			if (num15 > 0f)
			{
				c.Rect((num12 + num13 * num15 / 2f) * u, num14 * u, num13 * num15 * u, 2f * u, Faded(item.Accent, 0.9f * num4));
			}
		}
	}

	private void HintLine(HudCanvas c, float right, float y, float alpha, float u)
	{
		float num = right;
		for (int num2 = _hintParts.Length - 1; num2 >= 0; num2--)
		{
			string text = _hintWords[num2];
			if (text.Length != 0)
			{
				if (_hintParts[num2].IsKey)
				{
					float num3 = KeyCap.Width(c, text) / u;
					KeyCap.Draw(c, (num - num3 / 2f) * u, y * u, num3 * u, 20f * u, text, Faded(UIKitColors.Cockpit, 0.75f * alpha), Faded(UIKitColors.Bright, alpha), 0f, default(Color));
					num -= num3 + (_hintParts[num2].Wide ? 15f : 7f);
				}
				else
				{
					float num4 = c.Text(text, num * u, y * u, 14f, Faded(UIKitColors.Cockpit, 0.72f * alpha), HudAlign.Right, bold: true) / u;
					num -= num4 + 7f;
				}
			}
		}
	}

	private static Color Faded(Color c, float share)
	{
		return new Color(c.r, c.g, c.b, c.a * Ease.Clamp01(share));
	}

	private string Upper(int index, CommandItem item)
	{
		if (_upperOf[index] != item)
		{
			_upperOf[index] = item;
			_upper[index] = item.Name.ToUpperInvariant();
			_metaUses[index] = (_metaSeconds[index] = int.MinValue);
		}
		return _upper[index];
	}

	private string Meta(int index, CommandState state)
	{
		int num = (state.Cooling ? state.CooldownSeconds : 0);
		int num2 = (state.Cooling ? (-2147483647) : state.Uses);
		if (_metaSeconds[index] == num && _metaUses[index] == num2)
		{
			return _meta[index];
		}
		_metaSeconds[index] = num;
		_metaUses[index] = num2;
		_meta[index] = (state.Cooling ? (num + "<space=0.1em><size=62%><color=#D9F2FAB3>s</color></size>") : ((num2 < 0) ? "∞" : num2.ToString()));
		return _meta[index];
	}
}
