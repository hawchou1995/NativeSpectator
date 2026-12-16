using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class HudObjectives : HudWidget
{
	private HudLook? _laidLook;

	private const float ListWidth = 400f;

	private const float ListPadL = 16f;

	private const float ListPadR = 18f;

	private readonly LookSprite _intelIcon = new LookSprite("icon_objective_maze");

	private float _intelFrom;

	private const float StrikeSeconds = 0.6f;

	private const float SlideSeconds = 0.2f;

	private const float TagGap = 8f;

	private const float BoxPad = 10f;

	private const float BoxPadY = 8f;

	private const float IconColumn = 20f;

	private const float BarCap = 12f;

	private readonly List<string> _wrap = new List<string>();

	private readonly List<string> _text = new List<string>();

	private readonly List<string> _suffix = new List<string>();

	private readonly List<string> _shown = new List<string>();

	private readonly List<byte> _kind = new List<byte>();

	private readonly List<string> _marked = new List<string>();

	private readonly List<(int Start, int End)> _spans = new List<(int, int)>();

	private string _highlight = "";

	private float _unit = -1f;

	private readonly List<float> _since = new List<float>();

	private readonly List<string> _gone = new List<string>();

	private readonly List<byte> _goneKind = new List<byte>();

	private readonly List<float> _goneAt = new List<float>();

	private readonly Dictionary<string, float> _seen = new Dictionary<string, float>(StringComparer.Ordinal);

	private HudCanvas? _canvas;

	private int _version = -1;

	private float _px = -1f;

	private float _width = -1f;

	private bool _primed;

	private HudAlign _align;

	private readonly List<string> _intelLines = new List<string>();

	private int _intelVersion = -1;

	private float _intelUntil = float.NegativeInfinity;

	private float _intelUnit = -1f;

	public HudLook? Look { get; set; }

	public ObjectiveParts Parts { get; set; } = ObjectiveParts.All;

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public Color HeaderColour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.7f);

	public Color MainTagColour { get; set; } = UIKitColors.Orange;

	public Color SecondaryTagColour { get; set; } = UIKitColors.Amber;

	public Color OverloadTagColour { get; set; } = UIKitColors.Red;

	public Color TextColour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.95f);

	public Color SubColour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.72f);

	public Color HighlightColour { get; set; } = UIKitColors.Orange;

	public Color Backing { get; set; } = Color.clear;

	public float Chamfer { get; set; }

	public Color AccentBar { get; set; } = Color.clear;

	public float HeaderPx { get; set; } = 14f;

	public float TagPx { get; set; } = 14f;

	public float TextPx { get; set; } = 16f;

	public float SubPx { get; set; } = 14f;

	public bool ShowHeader { get; set; } = true;

	public Sprite? HeaderIcon { get; set; }

	public Sprite? TagIcon { get; set; }

	public bool Ruler { get; set; }

	public bool Transition { get; set; } = true;

	public bool DoneStrike { get; set; } = true;

	public bool ShowTimer { get; set; } = true;

	public bool ShowIntel { get; set; } = true;

	public Color IntelColour { get; set; } = UIKitColors.Orange;

	public Sprite? MapIcon { get; set; }

	public HudAlign? Align { get; set; }

	public float Width { get; set; } = 400f;

	public int MainLines { get; set; } = 2;

	public bool Cut { get; set; } = true;

	internal float TagSpace { get; set; } = 8f;

	private void TickLook(HudElement hud, HudLook baseLook, float now)
	{
		HudCanvas canvas = _canvas;
		bool flag = GameHudSettings.Show(HudPart.Objective);
		HudLook hudLook = baseLook.Scaled(GameHudSettings.Scale(HudPart.Objective));
		HudLook hudLook2 = baseLook.Scaled(GameHudSettings.Scale(HudPart.Intel));
		HudLookDraw.Begin(canvas, hudLook, hudLook.Prose);
		float num = HudLookDraw.Stage(canvas, hudLook);
		float unit = canvas.Unit;
		GameObjectives objectives = UIKit.Objectives;
		(float Left, float Right, float Top, float Bottom) tuple = HudLookDraw.Screen(hud);
		float item = tuple.Left;
		float item2 = tuple.Top;
		bool flag2 = hudLook.Panel == HudPanelStyle.Bare;
		bool flag3 = hudLook.Bar == HudBarStyle.Hatched;
		if ((Parts & ObjectiveParts.List) != 0)
		{
			TextPx = (flag3 ? hudLook.Body : hudLook.Em) * hudLook.Scale;
			SubPx = hudLook.Body * hudLook.Scale;
			HeaderPx = hudLook.Meta * hudLook.Scale;
			TagPx = (flag3 ? hudLook.Body : hudLook.Meta) * hudLook.Scale;
			Width = 366f * hudLook.Scale;
			Cut = false;
			TagSpace = ((flag2 || flag3) ? 12f : 34f);
			if (objectives.Version != _version || _px != TextPx || _width != Width || _unit != unit || _laidLook != hudLook)
			{
				_unit = unit;
				_laidLook = hudLook;
				Lay(objectives, now, unit);
			}
			if (flag)
			{
				List(canvas, hudLook, objectives, item + 80f * num, item2 - 44f * num, num, flag2, flag3);
			}
		}
		if (flag && (Parts & ObjectiveParts.Timer) != 0 && objectives.TimerActive && (objectives.TimerText.Length > 0 || objectives.TimerTitle.Length > 0))
		{
			Timer(canvas, hudLook, objectives, item2 - hudLook.TimerTop * num, num, flag2, flag3);
		}
		if ((Parts & ObjectiveParts.Intel) != 0 && GameHudSettings.Show(HudPart.Intel))
		{
			float num2 = HudLookDraw.Stage(canvas, hudLook2);
			canvas.Font = hudLook2.Prose;
			Intel(canvas, hudLook2, now, item + 80f * num2, item2 - 366f * num2, num2, flag2, flag3);
		}
		canvas.End();
	}

	private void List(HudCanvas c, HudLook look, GameObjectives objectives, float left, float top, float s, bool bare, bool hd)
	{
		if (_text.Count == 0)
		{
			return;
		}
		float num = 400f * s;
		float num2 = look.Meta * look.Scale;
		float px = (hd ? look.Body : look.Em) * look.Scale;
		float px2 = look.Body * look.Scale;
		float num3 = (bare ? 0f : 26f) * s;
		for (int i = 0; i < _text.Count; i++)
		{
			num3 += Height(_kind[i], look, s, i);
		}
		if (!hd)
		{
			HudLookDraw.Panel(c, look, left, top, num, num3, s, system: true);
		}
		else
		{
			c.Plate(left + num / 2f, top - num3 / 2f, num, num3, 0f, look.Plate);
		}
		if (look.EdgeRule > 0f)
		{
			c.Rect(left - look.EdgeRule * s, top - num3 / 2f, c.Unit, num3, HudLookDraw.Faded(look.Text, 0.3f));
		}
		float num4 = left + (bare ? 0f : 16f) * s;
		float num5 = top - (bare ? 0f : 12f) * s;
		bool flag = true;
		float num6;
		for (int j = 0; j < _text.Count; num5 -= num6, j++)
		{
			byte b = _kind[j];
			num6 = Height(b, look, s, j);
			float y = num5 - num6 / 2f;
			if (b < 1 || b > 3)
			{
				switch (b)
				{
				case 0:
					break;
				case 4:
					c.Font = look.Prose;
					c.Text(_text[j], num4, y, px, look.Text, HudAlign.Left, look.BoldText);
					continue;
				default:
					if (flag)
					{
						if (hd)
						{
							HudLookDraw.Box(c, num4 + 6f * s, y, 12f * s, 12f * s, 1.5f * s, look.Objective);
							c.Rect(num4 + 6f * s, y, 6f * s, 6f * s, look.Objective);
						}
						else
						{
							c.Rect(num4 + 3f * s + 7f * s, y, 14f * s, bare ? c.Unit : (4f * s), look.Accent);
						}
					}
					c.Font = look.Face;
					c.Text(_text[j], num4 + 26f * s, y, px2, (hd && flag) ? look.Objective : look.Text);
					c.Font = look.Prose;
					flag = false;
					continue;
				}
			}
			float num7 = num4;
			c.Tracking = look.TitleTracking;
			if (_text[j].Length > 0 && b != 0)
			{
				c.Font = (hd ? look.Name : look.Label);
				float px3 = (hd ? (look.Body * look.Scale) : num2);
				float num8 = c.TextWidth(_text[j], px3, bold: true);
				if (!bare && !hd)
				{
					c.Plate(num7 + num8 / 2f + 12f * s, y, num8 + 24f * s, num6 - 2f * s, 0f, TagChip(look));
					c.Text(_text[j], num7 + 12f * s, y, px3, look.Text, HudAlign.Left, bold: true);
					num7 += num8 + 34f * s;
				}
				else
				{
					num7 += c.Text(_text[j], num7, y, px3, look.Danger, HudAlign.Left, bold: true) + 12f * s;
				}
				c.Font = look.Prose;
			}
			string text = ((b == 0) ? _text[j] : _suffix[j]);
			if (text.Length > 0)
			{
				c.Text(text, num7, y, num2, look.Dim);
			}
			c.Tracking = 0f;
		}
	}

	private float Height(byte kind, HudLook look, float s, int index)
	{
		switch (kind)
		{
		case 0:
		case 1:
		case 2:
		case 3:
			return (((look.Bar == HudBarStyle.Hatched) ? look.Body : look.Meta) + 10f) * s;
		case 4:
			return (((look.Bar == HudBarStyle.Hatched) ? look.Body : look.Em) * 1.25f + ((index > 0 && _kind[index - 1] != 4) ? 6f : 0f)) * s;
		default:
			return (look.Body + 8f + ((index > 0 && _kind[index - 1] == 4) ? 6f : 0f)) * s;
		}
	}

	private static Color TagChip(HudLook look)
	{
		return new Color(look.Danger.r * 0.55f, look.Danger.g * 0.55f, look.Danger.b * 0.55f, 1f);
	}

	private void Timer(HudCanvas c, HudLook look, GameObjectives objectives, float cy, float s, bool bare, bool hd)
	{
		float num = look.Meta * look.Scale;
		float num2 = look.Big * look.Scale;
		string timerTitle = objectives.TimerTitle;
		string timerText = objectives.TimerText;
		c.Font = look.Label;
		c.Tracking = look.TitleTracking;
		float num3 = ((timerTitle.Length > 0) ? c.TextWidth(timerTitle, num) : 0f);
		c.Font = (hd ? look.Name : look.Face);
		c.Tracking = look.NameTracking;
		float num4 = ((timerText.Length > 0) ? c.TextWidth(timerText, num2, look.BoldFigures) : 0f);
		if (bare)
		{
			c.Font = look.Label;
			c.Tracking = look.TitleTracking;
			if (num3 > 0f)
			{
				c.Text(timerTitle, 0f, cy + num2 * 0.5f * c.Unit, num, look.Dim, HudAlign.Centre);
			}
			c.Font = look.Face;
			c.Tracking = look.NameTracking;
			if (num4 > 0f)
			{
				c.Text(timerText, 0f, cy - num * 0.3f * c.Unit, num2, look.Warn, HudAlign.Centre);
			}
			c.Tracking = 0f;
			return;
		}
		float num5 = (num2 / look.Scale * 1.1f + 6f) * s;
		float num6 = num3 + num4 + ((num3 > 0f && num4 > 0f) ? (14f * s) : 0f) + (hd ? 28f : 44f) * s;
		float num7 = (0f - num6) / 2f;
		HudLookDraw.Panel(c, look, num7, cy + num5 / 2f, num6, num5, s, system: true);
		float num8 = num7 + (hd ? 14f : 22f) * s;
		c.Font = look.Label;
		c.Tracking = look.TitleTracking;
		if (num3 > 0f)
		{
			num8 += c.Text(timerTitle, num8, cy, num, look.Objective) + 14f * s;
		}
		c.Font = (hd ? look.Name : look.Face);
		c.Tracking = look.NameTracking;
		if (num4 > 0f)
		{
			c.Text(timerText, num8, cy, num2, hd ? look.Warn : look.Text, HudAlign.Left, look.BoldFigures);
		}
		c.Tracking = 0f;
		c.Font = look.Prose;
	}

	private void Intel(HudCanvas c, HudLook look, float now, float left, float top, float s, bool bare, bool hd)
	{
		GameWardenIntel intel = UIKit.Intel;
		float em = look.Em * look.Scale;
		float px = look.Meta * look.Scale;
		float num = 400f * s;
		if (intel.Version != _intelVersion || _intelUnit != c.Unit)
		{
			if (intel.Version != _intelVersion)
			{
				_intelUntil = now + Math.Max(1f, intel.Duration);
				_intelFrom = now;
			}
			_intelVersion = intel.Version;
			_intelUnit = c.Unit;
			HudCanvas canvas = c;
			float u = c.Unit;
			TextWrap.Lines(RichText.Plain(RichText.StripTags(intel.Text)).Trim(), (string t) => canvas.TextWidth(t, em, bold: true) / u, 366f * look.Scale, 3, _intelLines);
		}
		if (now >= _intelUntil || _intelLines.Count == 0)
		{
			return;
		}
		float num2 = now - _intelFrom;
		float num3 = _intelUntil - now;
		c.Alpha = Ease.Clamp01(num2 / 0.3f) * Ease.Clamp01(num3 / 0.6f);
		float num4 = look.Em * 1.25f * s;
		float num5 = (bare ? 12f : 20f) * s + (look.Meta + 6f) * s + (float)_intelLines.Count * num4;
		if (bare)
		{
			Color colour = HudLookDraw.Faded(look.Text, 0.5f);
			c.Rect(left + num / 2f, top, num, c.Unit, colour);
			c.Rect(left + num / 2f, top - num5, num, c.Unit, colour);
		}
		else
		{
			c.Plate(left + num / 2f, top - num5 / 2f, num, num5, 0f, look.Plate);
			if (hd)
			{
				c.Rect(left + 2f * s, top - num5 / 2f, 4f * s, num5, look.Text);
			}
			else if (look.Brackets)
			{
				HudLookDraw.Brackets(c, look.Text, left, top, num, num5, s, 0f);
			}
		}
		float num6 = left + (bare ? 0f : (hd ? 16f : 16f)) * s;
		float num7 = top - (bare ? 6f : 9f) * s - (look.Meta + 6f) * s / 2f;
		c.Font = (hd ? look.Name : look.Label);
		string text = UIKit.Kit.Text("objectives.warden");
		float num8 = num6;
		Sprite sprite = _intelIcon.Get(look);
		if ((object)sprite != null)
		{
			c.Icon(sprite, num8 + 9f * s, num7, 18f * s, 18f * s, bare ? look.Dim : look.Objective);
			num8 += 24f * s;
		}
		c.Tracking = look.TitleTracking;
		c.Text(text, num8, num7, px, bare ? look.Dim : (hd ? look.Dim : look.Objective));
		c.Tracking = 0f;
		c.Font = look.Prose;
		num7 -= (look.Meta + 6f) * s / 2f;
		foreach (string intelLine in _intelLines)
		{
			num7 -= num4 / 2f;
			c.Text(intelLine, num6, num7, em, look.Text, HudAlign.Left, look.BoldText);
			num7 -= num4 / 2f;
		}
		c.Alpha = 1f;
	}

	internal HudObjectives()
	{
		PatchGroups.Ensure(PatchGroup.Objectives);
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
		_version = -1;
		_intelVersion = UIKit.Intel.Version;
		_intelLines.Clear();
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
		float u = _canvas.Unit;
		GameObjectives objectives = UIKit.Objectives;
		if (objectives.Version != _version || _px != TextPx || _width != Width || _unit != u)
		{
			_unit = u;
			Lay(objectives, now, u);
		}
		float num = Width * u;
		bool flag = ShowTimer && objectives.TimerActive && (objectives.TimerText.Length > 0 || objectives.TimerTitle.Length > 0);
		bool flag2 = objectives.MapViewers > 0;
		GameWardenIntel intel = UIKit.Intel;
		if (intel.Version != _intelVersion || _intelUnit != u)
		{
			if (intel.Version != _intelVersion)
			{
				_intelUntil = now + Math.Max(1f, intel.Duration);
			}
			_intelVersion = intel.Version;
			_intelUnit = u;
			HudCanvas canvas = _canvas;
			TextWrap.Lines(RichText.Plain(RichText.StripTags(intel.Text)).Trim(), (string s) => canvas.TextWidth(s, SubPx) / u, Width, 2, _intelLines);
		}
		bool flag3 = ShowIntel && now < _intelUntil && _intelLines.Count > 0;
		float num2 = 0f;
		for (int i = 0; i < _goneAt.Count; i++)
		{
			if (now - _goneAt[i] < 0.6f)
			{
				num2 += Line(_goneKind[i]);
			}
		}
		for (int j = 0; j < _text.Count; j++)
		{
			num2 += Line(_kind[j]);
		}
		num2 += (flag ? Line(5) : 0f) + (flag2 ? Line(5) : 0f) + (Ruler ? 6f : 0f) + (flag3 ? ((float)_intelLines.Count * Line(5)) : 0f);
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		int item2 = tuple.Y;
		_align = (HudAlign)(((int?)Align) ?? ((item < 0) ? 2 : ((item <= 0) ? 1 : 0)));
		bool flag4 = Backing.a > 0f || AccentBar.a > 0f;
		float num3 = (flag4 ? (10f * u) : 0f);
		float num4 = ((flag4 && num2 > 0f) ? (8f * u) : 0f);
		float num5 = num3 + ((flag4 && TagIcon != null && _align != HudAlign.Right) ? (20f * u) : 0f);
		float num6 = num + num5 + num3;
		float num7 = num2 * u + 2f * num4;
		float num8 = ScreenMath.Span(item, num6);
		float num9 = ScreenMath.Span(item2, num7) + num7;
		float num10 = ((_align == HudAlign.Right) ? (num8 + num3) : (num8 + num5));
		float num11 = ((_align == HudAlign.Right) ? (num10 + num) : ((_align == HudAlign.Centre) ? (num10 + num / 2f) : num10));
		float num12 = num9 - num4;
		if (num2 > 0f)
		{
			Box(num8, num9, num6, num7, u);
		}
		for (int k = 0; k < _text.Count; k++)
		{
			byte kind = _kind[k];
			float num13 = Line(kind) * u;
			num12 -= num13 / 2f;
			float num14 = now - _since[k];
			float num15 = ((Transition && num14 < 0.2f) ? Ease.OutCubic(num14 / 0.2f) : 1f);
			float num16 = (1f - num15) * 12f * u;
			Draw(_text[k], _suffix[k], kind, num11 + num16, num12, num15, u);
			if (k == 0 && Ruler)
			{
				num12 -= num13 / 2f + 3f * u;
				_canvas.Rect(num10 + num / 2f, num12, num, u, UIKitColors.Faded(UIKitColors.Cockpit, 0.15f));
				num12 -= 3f * u;
			}
			else
			{
				num12 -= num13 / 2f;
			}
		}
		for (int l = 0; l < _gone.Count; l++)
		{
			float num17 = now - _goneAt[l];
			if (!(num17 >= 0.6f))
			{
				float num18 = Line(_goneKind[l]) * u;
				num12 -= num18 / 2f;
				float alpha = 0.45f * (1f - num17 / 0.6f);
				float px = ((_goneKind[l] == 4) ? TextPx : SubPx);
				float num19 = _canvas.Text(_gone[l], num11 - (Transition ? (num17 / 0.6f * 12f * u) : 0f), num12, px, UIKitColors.Faded(TextColour, alpha), _align);
				float x = ((_align == HudAlign.Right) ? (num11 - num19 / 2f) : ((_align == HudAlign.Centre) ? num11 : (num11 + num19 / 2f)));
				_canvas.Rect(x, num12, num19 * Ease.OutCubic(Math.Min(1f, num17 / 0.25f)), u, UIKitColors.Faded(TextColour, alpha));
				num12 -= num18 / 2f;
			}
		}
		if (flag)
		{
			float num20 = Line(5) * u;
			num12 -= num20 / 2f;
			string timerTitle = objectives.TimerTitle;
			float num21 = ((objectives.TimerText.Length > 0) ? _canvas.Text(objectives.TimerText, num11, num12, SubPx, UIKitColors.Faded(UIKitColors.Amber, 0.95f), _align, bold: true) : 0f);
			if (timerTitle.Length > 0)
			{
				float x2 = ((_align == HudAlign.Right) ? (num11 - num21 - 10f * u) : (num11 + num21 + 10f * u));
				_canvas.Text(timerTitle, x2, num12, HeaderPx, HeaderColour, (_align == HudAlign.Right) ? HudAlign.Right : HudAlign.Left);
			}
			num12 -= num20 / 2f;
		}
		if (flag2)
		{
			float num22 = Line(5) * u;
			num12 -= num22 / 2f;
			float num23 = num11;
			float num24 = ((_align == HudAlign.Right) ? (-1f) : 1f);
			if (MapIcon != null)
			{
				int num25 = 0;
				while (num25 < objectives.MapViewers)
				{
					_canvas.Icon(MapIcon, num23 + num24 * 8f * u, num12, 14f * u, 14f * u, UIKitColors.Faded(UIKitColors.Cockpit, 0.7f));
					num25++;
					num23 += num24 * 18f * u;
				}
			}
			if (objectives.MapPrompt.Length > 0)
			{
				_canvas.Text(objectives.MapPrompt, num23 + num24 * 4f * u, num12, HeaderPx, HeaderColour, (_align == HudAlign.Right) ? HudAlign.Right : HudAlign.Left);
			}
			num12 -= num22 / 2f;
		}
		if (flag3)
		{
			float num26 = Line(5) * u;
			Color colour = UIKitColors.Faded(IntelColour, Math.Clamp((_intelUntil - now) / 0.5f, 0f, 1f));
			for (int m = 0; m < _intelLines.Count; m++)
			{
				num12 -= num26 / 2f;
				_canvas.Text(_intelLines[m], num11, num12, SubPx, colour, _align);
				num12 -= num26 / 2f;
			}
		}
		_canvas.End();
	}

	private void Box(float left, float top, float width, float height, float u)
	{
		HudCanvas canvas = _canvas;
		float num = Chamfer * u;
		if (Backing.a > 0f)
		{
			canvas.Plate(left + width / 2f, top - height / 2f, width, height, num, Backing);
		}
		if (AccentBar.a <= 0f)
		{
			return;
		}
		bool flag = _align == HudAlign.Right;
		float x = (flag ? (left + width - u) : (left + u));
		float num2 = top - (flag ? (2f * u) : (num + 2f * u));
		float num3 = top - height + (flag ? (num + 2f * u) : (3f * u));
		if (num2 <= num3)
		{
			return;
		}
		canvas.Rect(x, (num2 + num3) / 2f, 2f * u, num2 - num3, AccentBar);
		int num4;
		if (_kind.Count > 0)
		{
			byte b = _kind[0];
			if (b >= 1 && b <= 3)
			{
				num4 = _kind[0];
				goto IL_010d;
			}
		}
		num4 = 0;
		goto IL_010d;
		IL_010d:
		byte b2 = (byte)num4;
		if (b2 != 0)
		{
			float num5 = Math.Min(12f * u, num2 - num3);
			canvas.Rect(x, num2 - num5 / 2f, 2f * u, num5, b2 switch
			{
				2 => SecondaryTagColour,
				1 => MainTagColour,
				_ => OverloadTagColour,
			});
		}
	}

	private void Draw(string text, string suffix, byte kind, float x, float y, float alpha, float u)
	{
		(Color item, float item2, bool item3) = kind switch
		{
			0 => (HeaderColour, HeaderPx, false),
			1 => (MainTagColour, TagPx, true),
			2 => (SecondaryTagColour, TagPx, true),
			3 => (OverloadTagColour, TagPx, true),
			4 => (TextColour, TextPx, false),
			_ => (SubColour, SubPx, false),
		};
		item = UIKitColors.Faded(item, alpha);
		object obj2;
		switch (kind)
		{
		default:
			obj2 = null;
			break;
		case 1:
		case 2:
		case 3:
			obj2 = TagIcon;
			break;
		case 0:
			obj2 = HeaderIcon;
			break;
		}
		Sprite sprite = (Sprite)obj2;
		float num = ((text.Length > 0 && suffix.Length > 0) ? (8f * u) : 0f);
		float num2 = x;
		if (suffix.Length > 0 && _align == HudAlign.Right)
		{
			num2 = x - _canvas.Text(suffix, x, y, HeaderPx, UIKitColors.Faded(HeaderColour, alpha), HudAlign.Right) - num;
		}
		HudAlign hudAlign = ((_align != HudAlign.Centre || suffix.Length <= 0) ? _align : HudAlign.Left);
		float num3 = ((text.Length > 0) ? _canvas.Text(text, num2, y, item2, item, hudAlign, item3) : 0f);
		if (suffix.Length > 0 && _align != HudAlign.Right)
		{
			_canvas.Text(suffix, num2 + num3 + num, y, HeaderPx, UIKitColors.Faded(HeaderColour, alpha));
		}
		if (!(sprite == null))
		{
			float x2 = ((_align == HudAlign.Right) ? (num2 - num3 - 15f * u) : ((hudAlign == HudAlign.Centre) ? (x - num3 / 2f - 15f * u) : (x - 15f * u)));
			_canvas.Icon(sprite, x2, y, 14f * u, 14f * u, item);
		}
	}

	private float Line(byte kind)
	{
		if (kind <= 3)
		{
			if (kind == 0)
			{
				return HeaderPx + 6f;
			}
			return TagPx + 6f;
		}
		if (kind == 4)
		{
			return TextPx + 6f;
		}
		return SubPx + 6f;
	}

	private void Lay(GameObjectives objectives, float now, float u)
	{
		_version = objectives.Version;
		_px = TextPx;
		_width = Width;
		_highlight = ColorUtility.ToHtmlStringRGB(HighlightColour);
		List<(string, byte)> list = new List<(string, byte)>(_text.Count);
		for (int i = 0; i < _text.Count; i++)
		{
			list.Add((_text[i], _kind[i]));
		}
		_text.Clear();
		_kind.Clear();
		_suffix.Clear();
		_since.Clear();
		_shown.Clear();
		string text = (ShowHeader ? objectives.Header.Trim() : "");
		if (RichText.StripTags(text).Trim().Length == 0)
		{
			text = "";
		}
		for (int j = 0; j < objectives.Count; j++)
		{
			ObjectiveLayer objectiveLayer = objectives.Layer(j);
			if (objectiveLayer.Visible)
			{
				string text2 = RichText.StripTags(objectiveLayer.Tag).Trim();
				string text3 = WithoutTagEcho(text, text2);
				text = "";
				if (text2.Length > 0 || text3.Length > 0)
				{
					AddTag(text2, (byte)(1 + objectiveLayer.Tier), text3, u);
				}
				string text4 = ((objectiveLayer.Main.Length > 0) ? objectiveLayer.Main : objectiveLayer.Sub);
				Add(text4, 4, TextPx, Cut ? Math.Max(1, MainLines) : int.MaxValue, u);
				if (text4 != objectiveLayer.Sub)
				{
					Add(objectiveLayer.Sub, 5, SubPx, Cut ? 1 : int.MaxValue, u);
				}
			}
		}
		if (text.Length > 0)
		{
			Add(text, 0, HeaderPx, Cut ? 1 : int.MaxValue, u);
		}
		for (int k = 0; k < objectives.ProgressionCount; k++)
		{
			ObjectiveLine objectiveLine = objectives.Progression(k);
			string text5 = (Fresh(objectiveLine.Header) ? objectiveLine.Header : "");
			string text6 = (Fresh(objectiveLine.Text) ? objectiveLine.Text : "");
			string text7 = ((text5.Length > 0 && text6.Length > 0) ? (text5 + " · " + text6) : (text5 + text6));
			if (text7.Length != 0)
			{
				Add(text7, 5, SubPx, Cut ? 1 : int.MaxValue, u);
				break;
			}
		}
		for (int l = 0; l < _text.Count; l++)
		{
			float value;
			bool flag = _seen.TryGetValue(_text[l], out value);
			_since.Add((!flag && _primed) ? now : (flag ? value : (-10f)));
		}
		_seen.Clear();
		for (int m = 0; m < _text.Count; m++)
		{
			_seen[_text[m]] = _since[m];
		}
		if (_primed && DoneStrike)
		{
			foreach (var (text8, b) in list)
			{
				if (b >= 4 && !_seen.ContainsKey(text8))
				{
					_gone.Add(text8);
					_goneKind.Add(b);
					_goneAt.Add(now);
				}
			}
		}
		for (int num = _goneAt.Count - 1; num >= 0; num--)
		{
			if (now - _goneAt[num] >= 0.6f)
			{
				_gone.RemoveAt(num);
				_goneKind.RemoveAt(num);
				_goneAt.RemoveAt(num);
			}
		}
		_primed = true;
	}

	private static string WithoutTagEcho(string header, string tag)
	{
		if (header.Length == 0 || tag.Length == 0)
		{
			return header;
		}
		string text = RichText.StripTags(header);
		int num = text.LastIndexOf(" - ", StringComparison.Ordinal);
		if (num <= 0 || !text.Substring(num + 3).TrimStart().StartsWith(tag, StringComparison.OrdinalIgnoreCase))
		{
			return header;
		}
		return text.Substring(0, num).TrimEnd();
	}

	private void AddTag(string tag, byte kind, string suffix, float u)
	{
		int num = 0;
		if (suffix.Length > 0)
		{
			float val = Width - ((tag.Length > 0) ? (_canvas.TextWidth(tag, TagPx, bold: true) / u + TagSpace) : 0f);
			Wrap(suffix, HeaderPx, Math.Max(0f, val), Cut ? 1 : int.MaxValue, u);
			suffix = ((_wrap.Count > 0) ? RichText.Plain(_wrap[0]) : "");
			num = _wrap.Count;
		}
		_text.Add(RichText.Plain(tag));
		_kind.Add(kind);
		_suffix.Add(suffix);
		for (int i = 1; i < num; i++)
		{
			_text.Add(RichText.Plain(_wrap[i]));
			_kind.Add(0);
			_suffix.Add("");
		}
	}

	private void Add(string text, byte kind, float px, int lines, float u)
	{
		string text2 = Wrap(text, px, Width, lines, u);
		if (text2.Length != 0 && Fresh(text2))
		{
			_shown.Add(Key(text2));
			for (int i = 0; i < _marked.Count; i++)
			{
				_text.Add((kind == 0) ? RichText.Plain(_wrap[i]) : _marked[i]);
				_kind.Add(kind);
				_suffix.Add("");
			}
		}
	}

	private string Wrap(string raw, float px, float width, int maxLines, float u)
	{
		_marked.Clear();
		string text = RichText.Highlights(raw, _spans);
		int i;
		for (i = 0; i < text.Length && char.IsWhiteSpace(text[i]); i++)
		{
		}
		string text2 = text.Trim();
		if (text2.Length == 0)
		{
			return "";
		}
		HudCanvas canvas = _canvas;
		TextWrap.Lines(text2, (string s) => canvas.TextWidth(s, px) / u, width, maxLines, _wrap);
		int num = 0;
		foreach (string item in _wrap)
		{
			string text3 = ((item.EndsWith('…') && text2.IndexOf(item, num, StringComparison.Ordinal) < 0) ? item.Substring(0, item.Length - 1) : item);
			int num2 = text2.IndexOf(text3, num, StringComparison.Ordinal);
			if (num2 < 0)
			{
				num2 = num;
			}
			_marked.Add(RichText.Mark(item, i + num2, _spans, _highlight));
			num = num2 + text3.Length;
		}
		return text2;
	}

	private bool Fresh(string text)
	{
		string text2 = Key(RichText.StripTags(text));
		if (text2.Length == 0)
		{
			return false;
		}
		foreach (string item in _shown)
		{
			if (item.Contains(text2, StringComparison.Ordinal) || text2.Contains(item, StringComparison.Ordinal))
			{
				return false;
			}
		}
		return true;
	}

	private static string Key(string text)
	{
		string text2 = text.Trim();
		while (text2.Length > 0)
		{
			if (text2[0] == '[')
			{
				int num = text2.IndexOf(']');
				if (num > 0)
				{
					text2 = text2.Substring(num + 1).TrimStart();
					continue;
				}
			}
			if (text2[0] != '>' && text2[0] != '-' && text2[0] != '•')
			{
				break;
			}
			text2 = text2.Substring(1).TrimStart();
		}
		return text2.ToLowerInvariant();
	}
}
