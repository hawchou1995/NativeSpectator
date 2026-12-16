using System;
using System.Collections.Generic;
using ForgeCore;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace ForgeUI;

public sealed class HudCanvas
{
	private sealed class Pool<T> where T : Component
	{
		internal readonly List<T> Pieces = new List<T>();

		internal readonly List<Last> Last = new List<Last>();

		internal readonly PieceActivity Activity = new PieceActivity();

		internal int Used;

		internal readonly int Order;

		internal readonly int Step;

		internal Pool(int order, int step)
		{
			Order = order;
			Step = step;
		}
	}

	private struct Last
	{
		internal float A;

		internal float B;

		internal float C;

		internal float D;

		internal float E;

		internal float F;

		internal float R;

		internal float G;

		internal float Bl;

		internal float Al;

		internal float T;

		internal string? Text;

		internal Sprite? Sprite;

		internal byte Align;

		internal byte Face;

		internal int Typed;
	}

	private enum Fit : byte
	{
		Plain,
		Cut,
		Lean,
		Tile
	}

	private const byte Soft = 64;

	private const byte Outlined = 128;

	private const byte Wide = 32;

	private static readonly Color FringeRed = new Color(1f, 0.25f, 0.25f, 1f);

	private static readonly Color FringeBlue = new Color(0.3f, 0.55f, 1f, 1f);

	private UIKitFont? _font;

	private readonly HudElement _hud;

	private readonly Pool<TextMeshPro> _texts;

	private readonly Pool<TextMeshPro> _textGlows;

	private readonly Pool<TextMeshPro> _textFringes;

	private readonly Pool<SpriteRenderer> _rects;

	private readonly Pool<SpriteRenderer> _lines;

	private readonly Pool<SpriteRenderer> _cells;

	private readonly Pool<SpriteRenderer> _sprites;

	private readonly Pool<SpriteRenderer> _plates;

	private readonly Pool<SpriteRenderer> _forms;

	private readonly Pool<SpriteRenderer> _glows;

	private readonly Pool<SpriteRenderer> _fringes;

	private readonly Pool<SpriteRenderer>[] _spritePools;

	private readonly Pool<TextMeshPro>[] _textPools;

	private readonly HudShape[] _shapes = new HudShape[20];

	private int _generation = -1;

	private float _glow;

	private float _glowRadius;

	private float _fringe;

	private float _fringeShift;

	private float _tilt;

	private float _tiltWidth;

	private int _tiltFlow;

	private bool _revealing;

	private bool _overlay;

	private float _revealAge;

	private float _sweep;

	private float _lock;

	private float _x0;

	private float _x1;

	private float _y0;

	private float _y1;

	private int _revealFlow;

	private static readonly Color RevealLine = new Color(0.96f, 0.97f, 0.96f, 0.9f);

	private static readonly Color RevealBand = new Color(0.8f, 0.94f, 1f, 0.14f);

	private static readonly Color RevealBracket = new Color(0.8f, 0.94f, 1f, 0.95f);

	private const float OutlinePx = 16f;

	public const int MaxWidths = 1024;

	private readonly Dictionary<(string Text, float Size, byte Face, float Tracking), float> _widths = new Dictionary<(string, float, byte, float), float>();

	private readonly Dictionary<(string Text, float Px, bool Bold, float Width, float Tracking), string> _cut = new Dictionary<(string, float, bool, float, float), string>();

	private static readonly Dictionary<IntPtr, float> Lifts = new Dictionary<IntPtr, float>();

	private static readonly Dictionary<IntPtr, float> Caps = new Dictionary<IntPtr, float>();

	private static readonly Dictionary<(IntPtr Material, int Variant), Material> Variants = new Dictionary<(IntPtr, int), Material>();

	private static Shader? _outlineShader;

	private static bool _outlineShaderAsked;

	public UIKitFont Font
	{
		get
		{
			return _font ?? _hud.Font;
		}
		set
		{
			_font = value;
		}
	}

	public float Alpha { get; set; } = 1f;

	public float Outline { get; set; }

	public Color OutlineColour { get; set; } = new Color(0f, 0f, 0f, 0.6f);

	public float Tracking { get; set; }

	internal bool WideFaces { get; set; }

	internal UIKitFont? CapFace { get; set; }

	internal bool Shadowed { get; set; }

	public float Unit
	{
		get
		{
			if (!(_hud.HalfHeight > 0f))
			{
				return 1f;
			}
			return _hud.HalfHeight / 540f;
		}
	}

	private float OutlineKey => OutlineColour.r * 1000f + OutlineColour.g * 100f + OutlineColour.b * 10f + OutlineColour.a;

	public HudCanvas(HudElement hud, int rectOrder = -100, int lineOrder = -50, int cellOrder = -5, int spriteOrder = -20, int layer = 0, bool effectsOverPlates = false)
	{
		_hud = hud ?? throw new ArgumentNullException("hud");
		_texts = new Pool<TextMeshPro>(layer, 0);
		_textGlows = new Pool<TextMeshPro>(layer - 2, 0);
		_textFringes = new Pool<TextMeshPro>(layer - 1, 0);
		_rects = new Pool<SpriteRenderer>(layer + rectOrder, 1);
		_lines = new Pool<SpriteRenderer>(layer + lineOrder, 0);
		_cells = new Pool<SpriteRenderer>(layer + cellOrder, 0);
		_sprites = new Pool<SpriteRenderer>(layer + spriteOrder, 1);
		_plates = new Pool<SpriteRenderer>(layer + rectOrder - 400, 1);
		_forms = new Pool<SpriteRenderer>(layer + lineOrder - 10, 0);
		_glows = new Pool<SpriteRenderer>(layer + rectOrder - (effectsOverPlates ? 50 : 450), 0);
		_fringes = new Pool<SpriteRenderer>(layer + rectOrder - (effectsOverPlates ? 45 : 445), 0);
		_spritePools = new Pool<SpriteRenderer>[8] { _rects, _lines, _cells, _sprites, _plates, _forms, _glows, _fringes };
		_textPools = new Pool<TextMeshPro>[3] { _texts, _textGlows, _textFringes };
	}

	public bool Begin()
	{
		if (!Sync())
		{
			return false;
		}
		_texts.Used = (_textGlows.Used = (_textFringes.Used = 0));
		_rects.Used = (_lines.Used = (_cells.Used = (_sprites.Used = (_plates.Used = (_forms.Used = (_glows.Used = (_fringes.Used = 0)))))));
		float gameTime = ForgeCore.Frame.GameTime;
		bool effects = _hud.Effects;
		_glow = (effects ? UIKit.HudGlow.Effective(Plugin.Glow) : 0f);
		_glowRadius = Math.Max(0.5f, UIKit.HudGlow.Radius * Unit);
		_fringe = (effects ? UIKit.HudFringe.Effective(Plugin.Fringe, gameTime) : 0f);
		_fringeShift = UIKit.HudFringe.Pixels * UIKit.HudFringe.Boost(gameTime) * Unit;
		_tilt = _hud.Tilt;
		_tiltFlow = _hud.FlowX;
		_tiltWidth = Math.Max(1f, _hud.Slot.Width);
		_revealAge = gameTime - _hud.RevealedAt;
		_revealing = HudReveal.Running(_revealAge);
		if (_revealing)
		{
			_sweep = HudReveal.Sweep(_revealAge);
			_lock = HudReveal.Lock(_revealAge);
			_revealFlow = _hud.FlowX;
			LayoutEntry entry = _hud.Entry;
			HudReveal.Extent(_revealFlow, Math.Max(_hud.Slot.Width, entry.DrawnWidth), out _x0, out _x1);
			HudReveal.Extent(_hud.FlowY, Math.Max(_hud.Slot.Height, entry.DrawnHeight), out _y0, out _y1);
		}
		return true;
	}

	public void Sprite(Sprite sprite, float x, float y, float width, float height, Color colour, float degrees = 0f)
	{
		float num = TiltAt(x);
		y *= num;
		height *= num;
		Put(_sprites, sprite, Fit.Plain, x, y, width, height, degrees, 0f, colour);
		if (Lit(colour))
		{
			if (_fringe > 0f)
			{
				Put(_fringes, sprite, Fit.Plain, x - _fringeShift, y, width, height, degrees, 0f, Tint(FringeRed, colour, _fringe));
				Put(_fringes, sprite, Fit.Plain, x + _fringeShift, y, width, height, degrees, 0f, Tint(FringeBlue, colour, _fringe));
			}
			if (_glow > 0f)
			{
				float num2 = 2f * _glowRadius;
				Put(_glows, sprite, Fit.Plain, x, y, width + num2 * (float)Math.Sign(width), height + num2 * (float)Math.Sign(height), degrees, 0f, Faded(colour, _glow * 0.5f));
			}
		}
	}

	public void Icon(Sprite sprite, float x, float y, float boxWidth, float boxHeight, Color colour)
	{
		Vector3 size = sprite.bounds.size;
		var (num, num2) = IconFit.Fit(boxWidth, boxHeight, size.x, size.y);
		if (!(num <= 0f))
		{
			float num3 = TiltAt(x);
			Put(_sprites, sprite, Fit.Plain, x, y * num3, num / size.x, num2 / size.y * num3, 0f, 0f, colour);
		}
	}

	public void Rect(float x, float y, float width, float height, Color colour)
	{
		float num = TiltAt(x);
		y *= num;
		height *= num;
		Put(_rects, UIKitSprites.Pixel, Fit.Plain, x, y, width, height, 0f, 0f, colour);
		Effects(UIKitSprites.Pixel, Fit.Plain, x, y, width, height, 0f, 0f, colour, UIKitSprites.SoftBox);
	}

	public void Cell(float x, float y, float width, float height, Color colour)
	{
		float num = TiltAt(x);
		y *= num;
		height *= num;
		Put(_cells, UIKitSprites.Slant, Fit.Plain, x, y, width / 32f, height / 16f, 0f, 0f, colour);
		if (Lit(colour))
		{
			if (_fringe > 0f)
			{
				Put(_fringes, UIKitSprites.Slant, Fit.Plain, x - _fringeShift, y, width / 32f, height / 16f, 0f, 0f, Tint(FringeRed, colour, _fringe));
				Put(_fringes, UIKitSprites.Slant, Fit.Plain, x + _fringeShift, y, width / 32f, height / 16f, 0f, 0f, Tint(FringeBlue, colour, _fringe));
			}
			if (_glow > 0f)
			{
				Glow(UIKitSprites.SoftBox, x, y, width, height, 0f, colour);
			}
		}
	}

	public void Plate(float x, float y, float width, float height, float cut, Color colour)
	{
		float num = TiltAt(x);
		y *= num;
		height *= num;
		if (cut <= 0f)
		{
			Put(_plates, UIKitSprites.Pixel, Fit.Plain, x, y, width, height, 0f, 0f, colour);
		}
		else
		{
			Put(_plates, UIKitSprites.Chamfer, Fit.Cut, x, y, width, height, 0f, Math.Min(cut, Math.Min(width, height) / 2f), colour);
		}
	}

	public void Frame(float x, float y, float width, float height, float cut, Color colour)
	{
		if (cut <= 0f)
		{
			float num = width / 2f;
			float num2 = height / 2f;
			Line(x - num, y - num2, x + num, y - num2, 1.5f, colour);
			Line(x + num, y - num2, x + num, y + num2, 1.5f, colour);
			Line(x + num, y + num2, x - num, y + num2, 1.5f, colour);
			Line(x - num, y + num2, x - num, y - num2, 1.5f, colour);
		}
		else
		{
			float num3 = TiltAt(x);
			y *= num3;
			height *= num3;
			cut = Math.Min(cut, Math.Min(width, height) / 2f);
			Put(_forms, UIKitSprites.ChamferLine, Fit.Cut, x, y, width, height, 0f, cut, colour);
			Effects(UIKitSprites.ChamferLine, Fit.Cut, x, y, width, height, 0f, cut, colour, UIKitSprites.SoftRing);
		}
	}

	internal void Tiled(Sprite sprite, float x, float y, float width, float height, float tile, Color colour)
	{
		if (!(width <= 0f) && !(height <= 0f) && !(tile <= 0f))
		{
			float num = TiltAt(x);
			y *= num;
			height *= num;
			Put(_lines, sprite, Fit.Tile, x, y, width, height, 0f, tile, colour);
		}
	}

	public void Skew(float x, float y, float width, float height, float lean, Color colour)
	{
		if (Math.Abs(lean) < 0.01f)
		{
			Rect(x, y, width, height, colour);
			return;
		}
		float num = TiltAt(x);
		y *= num;
		height *= num;
		lean = Math.Clamp(lean, (0f - width) / 2f, width / 2f);
		Put(_forms, UIKitSprites.Skew, Fit.Lean, x, y, width, height, 0f, lean, colour);
		Effects(UIKitSprites.Skew, Fit.Lean, x, y, width, height, 0f, lean, colour, UIKitSprites.SoftBox);
	}

	public void Line(float x0, float y0, float x1, float y1, float thickness, Color colour)
	{
		y0 *= TiltAt(x0);
		y1 *= TiltAt(x1);
		float num = x1 - x0;
		float num2 = y1 - y0;
		float x2 = (x0 + x1) / 2f;
		float y2 = (y0 + y1) / 2f;
		float w = MathF.Sqrt(num * num + num2 * num2) + thickness * 0.5f;
		float degrees = MathF.Atan2(num2, num) * 57.29578f;
		Put(_lines, UIKitSprites.Pixel, Fit.Plain, x2, y2, w, thickness, degrees, 0f, colour);
		Effects(UIKitSprites.Pixel, Fit.Plain, x2, y2, w, thickness, degrees, 0f, colour, UIKitSprites.SoftBox);
	}

	public float Text(string text, float x, float y, float px, Color colour, HudAlign align = HudAlign.Left, bool bold = false)
	{
		y *= TiltAt(x);
		byte b = Face(bold);
		float num = PutText(_texts, text, x, y, px, colour, align, b, -1f);
		if (num <= 0f || !Lit(colour))
		{
			return num;
		}
		if (_fringe > 0f)
		{
			PutText(_textFringes, text, x - _fringeShift, y, px, Tint(FringeRed, colour, _fringe), align, b, num);
			PutText(_textFringes, text, x + _fringeShift, y, px, Tint(FringeBlue, colour, _fringe), align, b, num);
		}
		if (_glow > 0f)
		{
			PutText(_textGlows, text, x, y, px, Faded(colour, _glow * 0.6f), align, (byte)(b | 0x40u), num);
		}
		return num;
	}

	public float TextWidth(string text, float px, bool bold = false)
	{
		if (!Sync() || string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		byte b = Face(bold);
		float num = _hud.Px(px) * CapScale(b);
		(string, float, byte, float) key = (text, num, b, Tracking);
		if (_widths.TryGetValue(key, out var value))
		{
			return value;
		}
		TextMeshPro textMeshPro = Take(_texts);
		if (Math.Abs(textMeshPro.fontSize - num) > 0.001f)
		{
			textMeshPro.fontSize = num;
		}
		textMeshPro.characterSpacing = Tracking * 100f;
		Apply(textMeshPro, b, 0f, default(Color));
		_texts.Last[_texts.Used] = default(Last);
		if (_widths.Count >= 1024)
		{
			_widths.Clear();
		}
		return _widths[key] = Width(textMeshPro, text);
	}

	public string FitText(string text, float px, bool bold, float width)
	{
		if (string.IsNullOrEmpty(text) || TextWidth(text, px, bold) <= width)
		{
			return text;
		}
		(string, float, bool, float, float) key = (text, px, bold, width, Tracking);
		if (_cut.TryGetValue(key, out string value))
		{
			return value;
		}
		int num = text.Length - 1;
		while (num > 0 && TextWidth(text.Substring(0, num) + "…", px, bold) > width)
		{
			num--;
		}
		if (_cut.Count >= 1024)
		{
			_cut.Clear();
		}
		return _cut[key] = ((num == 0 && TextWidth("…", px, bold) > width) ? "" : (text.Substring(0, num) + "…"));
	}

	public void Wrap(string text, float px, bool bold, float width, List<string> into)
	{
		TextWrap.Lines(text, (string s) => TextWidth(s, px, bold), width, int.MaxValue, into);
	}

	public void Progress(ProgressGauge gauge, float left, float y, float width, float height, Color colour, float now)
	{
		if (gauge.Visible)
		{
			int length = ProgressBar.Build(_shapes, left, y, width, height, gauge.Fill, new HudColour(colour.r, colour.g, colour.b, colour.a), gauge.DoneAge, now);
			Shapes(_shapes.AsSpan(0, length));
		}
	}

	public void Ring(ProgressGauge gauge, float x, float y, float diameter, Color colour, Color track, bool disc = false)
	{
		if (!gauge.Visible)
		{
			return;
		}
		if (track.a > 0f)
		{
			Sprite(UIKitSprites.Pie(48, !disc), x, y, diameter, diameter, track);
		}
		if (gauge.Running)
		{
			int pieStep = gauge.PieStep;
			if (pieStep > 0)
			{
				Sprite(UIKitSprites.Pie(pieStep, !disc), x, y, diameter, diameter, colour);
			}
			return;
		}
		float doneAge = gauge.DoneAge;
		if (!(doneAge < 0f))
		{
			float num = ((doneAge <= 0.15f) ? (1f - doneAge / 0.15f) : 0f);
			float share = ((doneAge <= 0.15f) ? 1f : (1f - Ease.Clamp01((doneAge - 0.15f) / 0.25f)));
			Color c = Color.Lerp(colour, Color.white, num * 0.85f);
			Sprite(UIKitSprites.Pie(48, !disc), x, y, diameter, diameter, Faded(c, share));
		}
	}

	public void Shapes(ReadOnlySpan<HudShape> shapes)
	{
		ReadOnlySpan<HudShape> readOnlySpan = shapes;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			HudShape hudShape = readOnlySpan[i];
			Color colour = new Color(hudShape.R, hudShape.G, hudShape.B, hudShape.A);
			switch (hudShape.Kind)
			{
			case HudShapeKind.Rect:
				Rect(hudShape.X, hudShape.Y, hudShape.W, hudShape.H, colour);
				break;
			case HudShapeKind.Cell:
				Cell(hudShape.X, hudShape.Y, hudShape.W, hudShape.H, colour);
				break;
			default:
				Line(hudShape.X, hudShape.Y, hudShape.W, hudShape.H, hudShape.T, colour);
				break;
			}
		}
	}

	public void End()
	{
		if (_revealing)
		{
			RevealOverlay();
		}
		Trim(_rects);
		Trim(_lines);
		Trim(_cells);
		Trim(_sprites);
		Trim(_plates);
		Trim(_forms);
		Trim(_glows);
		Trim(_fringes);
		Trim(_texts);
		Trim(_textGlows);
		Trim(_textFringes);
	}

	public void Reserve()
	{
		if (!Sync())
		{
			return;
		}
		Pool<SpriteRenderer>[] array = Sprites();
		foreach (Pool<SpriteRenderer> pool in array)
		{
			pool.Used = 0;
			Pad(pool);
		}
		Pool<TextMeshPro>[] array2 = Texts();
		foreach (Pool<TextMeshPro> pool2 in array2)
		{
			pool2.Used = 0;
			int num = pool2.Pieces.Count + pool2.Pieces.Count / 4 + 4;
			while (pool2.Pieces.Count < num)
			{
				AddText(pool2);
			}
		}
		End();
	}

	public void PrepareText()
	{
		if (!Sync())
		{
			return;
		}
		Pool<TextMeshPro>[] array = Texts();
		for (int i = 0; i < array.Length; i++)
		{
			foreach (TextMeshPro piece in array[i].Pieces)
			{
				piece.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
			}
		}
	}

	public void Clear()
	{
		Pool<SpriteRenderer>[] array = Sprites();
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Used = 0;
		}
		Pool<TextMeshPro>[] array2 = Texts();
		for (int i = 0; i < array2.Length; i++)
		{
			array2[i].Used = 0;
		}
		End();
	}

	public void CellGauge(float x, float y, float width, float height, int cells, float value, float warnBelow, Color colour, Color warn)
	{
		if (!(value < 0f))
		{
			cells = Math.Clamp(cells, 1, 32);
			value = Math.Min(1f, value);
			float num = height / ((float)cells + (float)(cells - 1) * 0.2f);
			float num2 = num * 1.2f;
			int num3 = GaugeMath.CellState(value, warnBelow);
			Color color = ((num3 == 1) ? warn : colour);
			float num4 = y - height / 2f + num / 2f;
			for (int i = 0; i < cells; i++)
			{
				float num5 = GaugeMath.Segment(value, i, cells);
				Rect(x, num4 + (float)i * num2, width, num, (num5 >= 1f) ? color : ((num5 > 0f) ? Faded(color, 0.25f + 0.75f * num5) : Faded(UIKitColors.Cockpit, 0.13f)));
			}
			if (num3 == 2)
			{
				float num6 = num * 0.4f;
				Frame(x, y, width + 2f * num6, height + 2f * num6, 0f, Faded(UIKitColors.Red, 0.95f));
			}
		}
	}

	public float Chip(string text, float left, float y, Color fill, Color ink, Sprite? icon = null)
	{
		float num = ((icon != null) ? 34f : 15f);
		float num2 = TextWidth(text, 16f, bold: true) + num + 15f;
		Plate(left + num2 / 2f, y, num2, 34f, 8f, fill);
		if (icon != null)
		{
			Sprite(icon, left + 18f, y, 12f, 15f, ink, 25f);
		}
		Text(text, left + num, y, 16f, ink, HudAlign.Left, bold: true);
		return num2;
	}

	public bool Button(ref float right, float y, string text, bool on, Color accent, bool enabled = true)
	{
		float num = ButtonWidth(text);
		float x = right - num / 2f;
		right -= num + 10f;
		if (!enabled)
		{
			Frame(x, y, num, 34f, 8f, Faded(UIKitColors.Line, 0.25f));
			Text(text, x, y, 16f, UIKitColors.Dim, HudAlign.Centre, bold: true);
			HudPointer.Click(_hud, x, y, num, 34f, enabled: false);
			return false;
		}
		bool flag = HudPointer.Hover(_hud, x, y, num, 34f);
		bool down = HudPointer.PressedOn(_hud, x, y, num, 34f);
		Plate(x, y, num, 34f, 8f, on ? accent : UIKitColors.Shade);
		Pointed(x, y, num, 34f, 8f, accent, flag, down, on);
		Text(text, x, y, 16f, (on || flag) ? UIKitColors.Bright : UIKitColors.Text, HudAlign.Centre, bold: true);
		return HudPointer.Click(_hud, x, y, num, 34f);
	}

	public void Pointed(float x, float y, float width, float height, float cut, Color accent, bool over, bool down, bool selected, bool rest = true)
	{
		if (down && over)
		{
			Plate(x, y, width - 2f, height - 2f, cut, Faded(accent, 0.45f));
		}
		else if (over)
		{
			Plate(x, y, width, height, cut, Faded(accent, selected ? 0.25f : 0.18f));
		}
		Color colour = ((!selected) ? ((over || down) ? accent : Faded(UIKitColors.Line, 0.5f)) : (over ? UIKitColors.Text : UIKitColors.Bright));
		if (rest || over || down || selected)
		{
			Frame(x, y, width, height, cut, colour);
		}
	}

	public float ButtonWidth(string text)
	{
		return TextWidth(text, 16f, bold: true) + 36f;
	}

	private void RevealOverlay()
	{
		_overlay = true;
		float unit = Unit;
		if (_sweep > 0f && _sweep < 1f)
		{
			float other;
			float x = HudReveal.Front(_revealFlow, _x0, _x1, _sweep, out other);
			float y = (_y0 + _y1) / 2f;
			float height = _y1 - _y0 + 12f * unit;
			Rect(x, y, 28f * unit, _y1 - _y0, RevealBand);
			Rect(x, y, 2.5f * unit, height, RevealLine);
			if (!float.IsNaN(other))
			{
				Rect(other, y, 28f * unit, _y1 - _y0, RevealBand);
				Rect(other, y, 2.5f * unit, height, RevealLine);
			}
		}
		float num = ((_lock > 0f) ? _lock : 1f);
		float num2 = HudReveal.Burst(_revealAge) * 10f * unit;
		float num3 = _x0 - num2;
		float num4 = _x1 + num2;
		float num5 = _y0 - num2;
		float num6 = _y1 + num2;
		float arm = Math.Min(num4 - num3, num6 - num5) * 0.35f * HudReveal.Trace(_revealAge) + 2f * unit;
		Color colour = new Color(RevealBracket.r, RevealBracket.g, RevealBracket.b, RevealBracket.a * num);
		float thick = 2f * unit;
		Bracket(num3, num5, 1f, 1f, arm, thick, colour);
		Bracket(num4, num5, -1f, 1f, arm, thick, colour);
		Bracket(num3, num6, 1f, -1f, arm, thick, colour);
		Bracket(num4, num6, -1f, -1f, arm, thick, colour);
		_overlay = false;
	}

	private void Bracket(float x, float y, float sx, float sy, float arm, float thick, Color colour)
	{
		Line(x, y, x + sx * arm, y, thick, colour);
		Line(x, y, x, y + sy * arm, thick, colour);
	}

	private bool Hidden(float left, float right)
	{
		if (_revealing && !_overlay)
		{
			return HudReveal.Passed(_revealFlow, _x0, _x1, _sweep, left, right) <= 0f;
		}
		return false;
	}

	private Color Flashed(Color c)
	{
		if (_revealing && !_overlay && !(_lock <= 0f) && Lit(c))
		{
			return new Color(c.r + (1f - c.r) * _lock * 0.85f, c.g + (1f - c.g) * _lock * 0.85f, c.b + (1f - c.b) * _lock * 0.85f, c.a);
		}
		return c;
	}

	private float TiltAt(float x)
	{
		if (_tilt == 0f || _tiltFlow == 0)
		{
			return 1f;
		}
		float num = ((_tiltFlow > 0) ? (_tiltWidth - x) : (x + _tiltWidth));
		return 1f + _tilt * Math.Clamp(num / _tiltWidth, 0f, 1f);
	}

	private void Effects(Sprite sprite, Fit fit, float x, float y, float w, float h, float degrees, float cut, Color colour, Sprite glow)
	{
		if (Lit(colour))
		{
			if (_fringe > 0f)
			{
				Put(_fringes, sprite, fit, x - _fringeShift, y, w, h, degrees, cut, Tint(FringeRed, colour, _fringe));
				Put(_fringes, sprite, fit, x + _fringeShift, y, w, h, degrees, cut, Tint(FringeBlue, colour, _fringe));
			}
			if (_glow > 0f)
			{
				Glow(glow, x, y, w, h, degrees, colour);
			}
		}
	}

	private void Glow(Sprite soft, float x, float y, float w, float h, float degrees, Color colour)
	{
		float glowRadius = _glowRadius;
		Put(_glows, soft, Fit.Cut, x, y, Math.Abs(w) + 2f * glowRadius, Math.Abs(h) + 2f * glowRadius, degrees, glowRadius, Faded(colour, _glow * 0.5f));
	}

	private static bool Lit(Color c)
	{
		if (c.a > 0.02f)
		{
			return Math.Max(c.r, Math.Max(c.g, c.b)) > 0.35f;
		}
		return false;
	}

	private static Color Faded(Color c, float share)
	{
		return new Color(c.r, c.g, c.b, c.a * share);
	}

	private static Color Tint(Color tint, Color c, float share)
	{
		return new Color(tint.r * c.r, tint.g * c.g, tint.b * c.b, c.a * share);
	}

	private void Put(Pool<SpriteRenderer> pool, Sprite sprite, Fit fit, float x, float y, float w, float h, float degrees, float cut, Color colour)
	{
		if (Alpha < 1f)
		{
			colour.a *= Math.Max(0f, Alpha);
		}
		if (_revealing)
		{
			float num = Math.Abs(w) / 2f;
			if (Hidden(x - num, x + num))
			{
				return;
			}
			if (pool != _plates)
			{
				colour = Flashed(colour);
			}
		}
		SpriteRenderer spriteRenderer = Take(pool, sprite);
		int index = pool.Used++;
		bool flag = Revive(spriteRenderer, pool, index);
		Last last = pool.Last[index];
		if (!flag && last.Text != null && NativeObjects.Same(last.Sprite, sprite) && last.A == x && last.B == y && last.C == w && last.D == h && last.E == degrees && last.F == cut && last.R == colour.r && last.G == colour.g && last.Bl == colour.b && last.Al == colour.a)
		{
			return;
		}
		pool.Last[index] = new Last
		{
			A = x,
			B = y,
			C = w,
			D = h,
			E = degrees,
			F = cut,
			R = colour.r,
			G = colour.g,
			Bl = colour.b,
			Al = colour.a,
			Text = "",
			Sprite = sprite
		};
		if (!NativeObjects.Same(last.Sprite, sprite) || flag)
		{
			spriteRenderer.sprite = sprite;
		}
		Transform transform = spriteRenderer.transform;
		transform.localPosition = new Vector3(x, y, 0f);
		transform.localRotation = ((degrees == 0f) ? Quaternion.identity : Quaternion.Euler(0f, 0f, degrees));
		switch (fit)
		{
		case Fit.Cut:
			if (spriteRenderer.drawMode != SpriteDrawMode.Sliced)
			{
				spriteRenderer.drawMode = SpriteDrawMode.Sliced;
			}
			transform.localScale = new Vector3(cut, cut, 1f);
			spriteRenderer.size = new Vector2(w / cut, h / cut);
			break;
		case Fit.Lean:
			if (spriteRenderer.drawMode != SpriteDrawMode.Sliced)
			{
				spriteRenderer.drawMode = SpriteDrawMode.Sliced;
			}
			transform.localScale = new Vector3(cut, 1f, 1f);
			spriteRenderer.size = new Vector2(w / Math.Abs(cut), h);
			break;
		case Fit.Tile:
			if (spriteRenderer.drawMode != SpriteDrawMode.Tiled)
			{
				spriteRenderer.drawMode = SpriteDrawMode.Tiled;
			}
			transform.localScale = new Vector3(cut, cut, 1f);
			spriteRenderer.size = new Vector2(w / cut, h / cut);
			break;
		default:
			if (spriteRenderer.drawMode != 0)
			{
				spriteRenderer.drawMode = SpriteDrawMode.Simple;
			}
			transform.localScale = new Vector3(w, h, 1f);
			break;
		}
		spriteRenderer.color = colour;
	}

	private float PutText(Pool<TextMeshPro> pool, string text, float x, float y, float px, Color colour, HudAlign align, byte face, float knownWidth)
	{
		if (Outline > 0f && (face & 0x40) == 0 && pool == _texts)
		{
			face = (byte)(face | 0x80u);
		}
		bool flag = (face & 0x80) != 0;
		if (Alpha < 1f)
		{
			colour.a *= Math.Max(0f, Alpha);
		}
		bool flag2 = Shadowed && flag;
		float num = (flag ? (OutlineKey + (flag2 ? 100000f : 0f)) : 0f);
		float num2 = (flag ? LineWidth(px) : 0f);
		TextMeshPro textMeshPro = Take(pool);
		int index = pool.Used++;
		GameObject gameObject = textMeshPro.gameObject;
		bool flag3 = pool.Activity.Wake(index);
		if (flag3)
		{
			gameObject.SetActive(value: true);
		}
		Last last = (flag3 ? default(Last) : pool.Last[index]);
		bool flag4 = last.Text != null && ((object)last.Text == text || string.Equals(last.Text, text, StringComparison.Ordinal));
		if (!_revealing && !flag3 && flag4 && last.Typed == 0 && last.A == x && last.B == y && last.C == px && last.R == colour.r && last.G == colour.g && last.Bl == colour.b && last.Al == colour.a && (uint)last.Align == (uint)align && last.Face == face && last.E == num2 && last.F == num && last.T == Tracking)
		{
			return last.D;
		}
		if (!flag4)
		{
			textMeshPro.SetText(text);
		}
		float num3 = _hud.Px(px) * CapScale(face);
		if (Math.Abs(textMeshPro.fontSize - num3) > 0.001f)
		{
			textMeshPro.fontSize = num3;
		}
		float num4 = Tracking * 100f;
		if (textMeshPro.characterSpacing != num4)
		{
			textMeshPro.characterSpacing = num4;
		}
		if (last.Face != face || last.E != num2 || last.F != num)
		{
			Apply(textMeshPro, face, num2, OutlineColour, flag2);
		}
		if (textMeshPro.alignment != TextAlignmentOptions.MidlineLeft)
		{
			textMeshPro.alignment = TextAlignmentOptions.MidlineLeft;
		}
		if (textMeshPro.rectTransform.pivot.x != 0f)
		{
			textMeshPro.rectTransform.pivot = new Vector2(0f, 0.5f);
		}
		float num5 = ((knownWidth >= 0f) ? knownWidth : ((flag4 && last.C == px && last.Face == face && last.T == Tracking) ? last.D : Width(textMeshPro, text)));
		float num6 = align switch
		{
			HudAlign.Centre => x - num5 / 2f,
			HudAlign.Left => x,
			_ => x - num5,
		};
		int typed = 0;
		int num7 = int.MaxValue;
		if (_revealing && !_overlay)
		{
			float num8 = HudReveal.Passed(_revealFlow, _x0, _x1, _sweep, num6, num6 + num5);
			if (num8 < 1f)
			{
				num7 = (int)MathF.Ceiling((float)text.Length * num8);
				typed = num7 + 1;
			}
			colour = Flashed(colour);
		}
		if (textMeshPro.maxVisibleCharacters != num7)
		{
			textMeshPro.maxVisibleCharacters = num7;
		}
		pool.Last[index] = new Last
		{
			A = x,
			B = y,
			C = px,
			D = num5,
			E = num2,
			F = num,
			R = colour.r,
			G = colour.g,
			Bl = colour.b,
			Al = colour.a,
			Align = (byte)align,
			Face = face,
			Text = text,
			Typed = typed,
			T = Tracking
		};
		textMeshPro.transform.localPosition = new Vector3(num6, y - Lift(textMeshPro.font) * num3, 0f);
		textMeshPro.color = colour;
		return num5;
	}

	private static float Lift(TMP_FontAsset? font)
	{
		if (font == null)
		{
			return 0f;
		}
		IntPtr pointer = font.Pointer;
		if (Lifts.TryGetValue(pointer, out var value))
		{
			return value;
		}
		FaceInfo faceInfo = font.faceInfo;
		value = (((float)faceInfo.pointSize > 0f) ? ((faceInfo.capLine * 0.5f - (faceInfo.ascentLine + faceInfo.descentLine) * 0.5f) / (float)faceInfo.pointSize) : 0f);
		Lifts[pointer] = value;
		return value;
	}

	private float LineWidth(float px)
	{
		if (!CapFace.HasValue || px <= 0f)
		{
			return Outline;
		}
		return Math.Clamp(MathF.Round(Outline * 16f / px / 0.02f) * 0.02f, 0.04f, Outline * 1.5f);
	}

	private float CapScale(byte face)
	{
		UIKitFont? capFace = CapFace;
		if (capFace.HasValue)
		{
			UIKitFont valueOrDefault = capFace.GetValueOrDefault();
			float num = Cap(FontOf(face));
			float num2 = Cap(Hud.Faces(valueOrDefault, WideFaces)?.Regular);
			if (!(num > 0f) || !(num2 > 0f))
			{
				return 1f;
			}
			return num2 / num;
		}
		return 1f;
	}

	private static TMP_FontAsset? FontOf(byte face)
	{
		int num = (face & -225) - 1;
		UIKitFonts.Set set = Hud.Faces((UIKitFont)(num / 2), (face & 0x20) != 0);
		if (set == null)
		{
			return Hud.GameFace;
		}
		if ((num & 1) != 1)
		{
			return set.Regular;
		}
		return set.Bold;
	}

	private static float Cap(TMP_FontAsset? font)
	{
		if (font == null)
		{
			return 0f;
		}
		if (Caps.TryGetValue(font.Pointer, out var value))
		{
			return value;
		}
		FaceInfo faceInfo = font.faceInfo;
		value = (((float)faceInfo.pointSize > 0f) ? (faceInfo.capLine / (float)faceInfo.pointSize) : 0f);
		Caps[font.Pointer] = value;
		return value;
	}

	private byte Face(bool bold)
	{
		bool flag = Hud.Faces(Font, WideFaces) != null;
		return (byte)(1 + 2 * (int)(flag ? Font : UIKitFont.Game) + (bold ? 1 : 0) + ((flag && WideFaces) ? 32 : 0));
	}

	private static void Apply(TextMeshPro label, byte face, float outline, Color outlineColour, bool shadow = false)
	{
		bool flag = (face & 0x40) != 0;
		bool flag2 = (face & 0x80) != 0;
		int num = (face & -225) - 1;
		bool flag3 = (num & 1) == 1;
		UIKitFonts.Set set = Hud.Faces((UIKitFont)(num / 2), (face & 0x20) != 0);
		TMP_FontAsset tMP_FontAsset = ((set == null) ? Hud.GameFace : (flag3 ? set.Bold : set.Regular));
		if (tMP_FontAsset != null)
		{
			Material material = ((set != null) ? tMP_FontAsset.material : (Hud.GameMaterial ?? tMP_FontAsset.material));
			if (flag)
			{
				material = SoftMaterial(material);
			}
			else if (flag2)
			{
				material = OutlineMaterial(material, outline, outlineColour, shadow);
			}
			label.font = tMP_FontAsset;
			label.fontSharedMaterial = material;
		}
		TMPro.FontStyles fontStyles = ((set == null && flag3) ? TMPro.FontStyles.Bold : TMPro.FontStyles.Normal);
		if (label.fontStyle != fontStyles)
		{
			label.fontStyle = fontStyles;
		}
	}

	private static Material SoftMaterial(Material source)
	{
		(IntPtr, int) key = (source.Pointer, -1);
		if (Variants.TryGetValue(key, out Material value) && value != null && !value.WasCollected)
		{
			return value;
		}
		Material material = new Material(source)
		{
			name = source.name + " (ForgeUI glow)",
			hideFlags = HideFlags.HideAndDontSave
		};
		if (material.HasProperty("_FaceDilate"))
		{
			material.SetFloat("_FaceDilate", 0.35f);
		}
		if (material.HasProperty("_OutlineSoftness"))
		{
			material.SetFloat("_OutlineSoftness", 0.75f);
		}
		if (material.HasProperty("_UnderlayColor"))
		{
			material.SetColor("_UnderlayColor", Color.clear);
		}
		Variants[key] = material;
		return material;
	}

	private static Material OutlineMaterial(Material source, float width, Color colour, bool shadow)
	{
		(IntPtr, int) key = (source.Pointer, HashCode.Combine(width, colour.r, colour.g, colour.b, colour.a, shadow));
		if (Variants.TryGetValue(key, out Material value) && value != null && !value.WasCollected)
		{
			return value;
		}
		Material material = new Material(source)
		{
			name = source.name + " (ForgeUI outline)",
			hideFlags = HideFlags.HideAndDontSave
		};
		if (!_outlineShaderAsked)
		{
			_outlineShaderAsked = true;
			_outlineShader = Shader.Find("TextMeshPro/Distance Field");
			if (_outlineShader == null)
			{
				Plugin.Error("ui-hud-text-material-has-no-outline", "The game has no 'TextMeshPro/Distance Field' shader; HUD texts are drawn without an outline.");
			}
		}
		if (_outlineShader != null)
		{
			material.shader = _outlineShader;
		}
		if (material.HasProperty("_OutlineWidth"))
		{
			material.EnableKeyword("OUTLINE_ON");
			material.SetFloat("_OutlineWidth", width);
			material.SetColor("_OutlineColor", colour);
			if (material.HasProperty("_FaceDilate"))
			{
				material.SetFloat("_FaceDilate", width);
			}
			if (material.HasProperty("_UnderlayColor"))
			{
				material.EnableKeyword("UNDERLAY_ON");
				material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, shadow ? 0.85f : 0.6f));
				material.SetFloat("_UnderlayOffsetX", 0f);
				material.SetFloat("_UnderlayOffsetY", 0f);
				material.SetFloat("_UnderlayDilate", width);
				material.SetFloat("_UnderlaySoftness", shadow ? 0.6f : 0.5f);
			}
			TMPro.ShaderUtilities.UpdateShaderRatios(material);
		}
		else
		{
			Plugin.Error("ui-hud-text-material-has-no-outline", "The HUD text material " + source.name + " has no outline; texts are drawn without one.");
		}
		Variants[key] = material;
		return material;
	}

	private static float Width(TextMeshPro label, string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return 0f;
		}
		label.text = text;
		label.ForceMeshUpdate(ignoreActiveState: true);
		return Math.Max(label.preferredWidth, label.textBounds.size.x) * label.transform.localScale.x;
	}

	private Pool<SpriteRenderer>[] Sprites()
	{
		return _spritePools;
	}

	private Pool<TextMeshPro>[] Texts()
	{
		return _textPools;
	}

	private bool Sync()
	{
		if (_hud.Root == null)
		{
			return false;
		}
		if (_generation == _hud.Generation)
		{
			return true;
		}
		_generation = _hud.Generation;
		_widths.Clear();
		Pool<SpriteRenderer>[] array = Sprites();
		foreach (Pool<SpriteRenderer> obj in array)
		{
			obj.Pieces.Clear();
			obj.Last.Clear();
			obj.Activity.Clear();
			obj.Used = 0;
		}
		Pool<TextMeshPro>[] array2 = Texts();
		foreach (Pool<TextMeshPro> obj2 in array2)
		{
			obj2.Pieces.Clear();
			obj2.Last.Clear();
			obj2.Activity.Clear();
			obj2.Used = 0;
		}
		return true;
	}

	private SpriteRenderer Take(Pool<SpriteRenderer> pool, Sprite sprite)
	{
		if (pool.Used == pool.Pieces.Count)
		{
			SpriteRenderer piece = _hud.AddSprite(sprite, pool.Order + pool.Step * pool.Pieces.Count);
			Add(pool, piece);
		}
		return pool.Pieces[pool.Used];
	}

	private TextMeshPro Take(Pool<TextMeshPro> pool)
	{
		if (pool.Used == pool.Pieces.Count)
		{
			AddText(pool);
		}
		return pool.Pieces[pool.Used];
	}

	private void AddText(Pool<TextMeshPro> pool)
	{
		TextMeshPro textMeshPro = _hud.AddText();
		if (pool.Order != 0)
		{
			MeshRenderer component = textMeshPro.GetComponent<MeshRenderer>();
			if (component != null)
			{
				component.sortingOrder += pool.Order;
			}
		}
		Add(pool, textMeshPro);
	}

	private void Pad(Pool<SpriteRenderer> pool)
	{
		int num = pool.Pieces.Count + pool.Pieces.Count / 4 + 4;
		while (pool.Pieces.Count < num)
		{
			SpriteRenderer piece = _hud.AddSprite(UIKitSprites.Pixel, pool.Order + pool.Step * pool.Pieces.Count);
			Add(pool, piece);
		}
	}

	private static void Add<T>(Pool<T> pool, T piece) where T : Component
	{
		pool.Pieces.Add(piece);
		pool.Last.Add(default(Last));
		pool.Activity.Added(piece.gameObject.activeSelf);
	}

	private static bool Revive(SpriteRenderer sprite, Pool<SpriteRenderer> pool, int index)
	{
		if (!pool.Activity.Wake(index))
		{
			return false;
		}
		sprite.gameObject.SetActive(value: true);
		pool.Last[index] = default(Last);
		return true;
	}

	private static void Trim<T>(Pool<T> pool) where T : Component
	{
		int lit = pool.Activity.Lit;
		for (int i = pool.Used; i < lit; i++)
		{
			if (pool.Activity.Sleep(i))
			{
				pool.Pieces[i].gameObject.SetActive(value: false);
			}
			pool.Last[i] = default(Last);
		}
		pool.Activity.Settled(pool.Used);
	}
}
