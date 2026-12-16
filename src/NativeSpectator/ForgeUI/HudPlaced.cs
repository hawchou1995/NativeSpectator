using System;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudPlaced : HudWidget
{
	private const float SmallShare = 0.4f;

	private const float MinSmallPx = 12f;

	private const float LineStep = 1.18f;

	private const float GapPx = 14f;

	private const float ThinPx = 3f;

	private const float CellPx = 5f;

	private const float CellGapPx = 6f;

	private const float TrackAlpha = 0.2f;

	private const int MaxCells = 32;

	private HudPlacement _placement;

	private HudPlacedKind _kind;

	private UIText? _text;

	private Color? _colour;

	private Color? _lowColour;

	private float _lowBelow = float.NegativeInfinity;

	private float _textPx = 20f;

	private float _setAt;

	private double _value;

	private double _maximum;

	private double _rate;

	private HudCanvas? _canvas;

	private int _version;

	private int _drawnVersion = -1;

	private int _drawnScreen = -1;

	private int _drawnLanguage = -1;

	private PlacedReading _drawn;

	public HudPlacement Placement
	{
		get
		{
			return _placement;
		}
		set
		{
			_placement = value;
			_version++;
		}
	}

	public HudPlacedKind Kind
	{
		get
		{
			return _kind;
		}
		set
		{
			_kind = value;
			_version++;
		}
	}

	public UIText? Text
	{
		get
		{
			return _text;
		}
		set
		{
			_text = value;
			_version++;
		}
	}

	public Color? Colour
	{
		get
		{
			return _colour;
		}
		set
		{
			_colour = value;
			_version++;
		}
	}

	public Color? LowColour
	{
		get
		{
			return _lowColour;
		}
		set
		{
			_lowColour = value;
			_version++;
		}
	}

	public float LowBelow
	{
		get
		{
			return _lowBelow;
		}
		set
		{
			_lowBelow = value;
			_version++;
		}
	}

	public float TextPx
	{
		get
		{
			return _textPx;
		}
		set
		{
			_textPx = value;
			_version++;
		}
	}

	public double Rate
	{
		get
		{
			return _rate;
		}
		set
		{
			float gameTime = Frame.GameTime;
			_value = Current(gameTime);
			_setAt = gameTime;
			_rate = value;
			_version++;
		}
	}

	internal HudPlaced(HudPlacement placement)
	{
		_placement = placement;
	}

	public void Set(double value, double max = 0.0, double elapsed = 0.0)
	{
		_value = value;
		_maximum = max;
		_setAt = Frame.GameTime - (float)elapsed;
		_version++;
	}

	private double Current(float now)
	{
		if (_rate != 0.0)
		{
			return PlacedReading.Carried(_value, _maximum, _rate, now - _setAt);
		}
		return _value;
	}

	internal override void Build(HudElement hud)
	{
		hud.SetDrawn(0f, 0f);
		hud.Effects = false;
		UIKitColors.Refresh();
		_canvas = new HudCanvas(hud);
		_drawnVersion = -1;
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null)
		{
			return;
		}
		bool flag = _drawnVersion == _version && _drawnScreen == hud.ScreenVersion && _drawnLanguage == UITexts.Version;
		if (flag && _rate == 0.0)
		{
			return;
		}
		double value = Current(now);
		PlacedReading reading = PlacedReading.Of(value, _maximum, _lowBelow);
		if (!flag || !reading.Equals(_drawn))
		{
			_drawnVersion = _version;
			_drawnScreen = hud.ScreenVersion;
			_drawnLanguage = UITexts.Version;
			_drawn = reading;
			if (_canvas.Begin())
			{
				Draw(hud, _canvas, in reading, value);
				_canvas.End();
			}
		}
	}

	private void Draw(HudElement hud, HudCanvas canvas, in PlacedReading reading, double value)
	{
		HudBox box = _placement.Box(hud.HalfWidth, hud.HalfHeight);
		float num = HudPlacement.Unit(hud.HalfHeight);
		float num2 = _textPx * num;
		Color color = ((!reading.Low) ? (_colour ?? UIKitColors.Text) : (_lowColour ?? UIKitColors.Alert));
		Color color2 = UIKitColors.Faded(color, 0.2f);
		string text = hud.Show(_text);
		string text2 = HudClock.Text(value);
		switch (_kind)
		{
		case HudPlacedKind.Bar:
		{
			Split(text, out string head, out string tail);
			float num7 = box.Left;
			float num8 = box.Right;
			float y = (box.Bottom + box.Top) / 2f;
			if (head.Length > 0)
			{
				num7 += canvas.Text(Filled(head, in reading, text2), num7, y, num2, color) + 14f * num;
			}
			if (tail.Length > 0)
			{
				num8 -= canvas.Text(Filled(tail, in reading, text2), num8, y, num2, color, HudAlign.Right) + 14f * num;
			}
			if (!(num8 <= num7))
			{
				float num9 = (num8 - num7) * reading.Fill;
				canvas.Rect((num7 + num8) / 2f, y, num8 - num7, 3f * num, color2);
				if (num9 > 0f)
				{
					canvas.Rect(num7 + num9 / 2f, y, num9, 3f * num, color);
				}
			}
			break;
		}
		case HudPlacedKind.Segments:
		{
			float num10 = 5f * num;
			float num11 = 6f * num;
			int num12 = (int)Math.Clamp(reading.Maximum, 1L, 32L);
			float num13 = (box.Width - num11 * (float)(num12 - 1)) / (float)num12;
			for (int i = 0; i < num12; i++)
			{
				canvas.Rect(box.Left + ((float)i + 0.5f) * num13 + (float)i * num11, box.Bottom + num10 / 2f, num13, num10, (i < reading.Value) ? color : color2);
			}
			Lines(canvas, Filled(text, in reading, text2), box, box.Bottom + num10 + num11, box.Top, num2, color);
			break;
		}
		case HudPlacedKind.Time:
		{
			int num3 = HudPlacedText.FirstPlaceholder(text);
			string text3 = ((num3 < 0) ? text.Trim() : text.Substring(0, num3).Trim());
			string line = ((num3 < 0) ? text2 : Filled(text.Substring(num3), in reading, text2));
			float num4 = Math.Max(12f * num, num2 * 0.4f);
			float num5 = num2 * 1.18f + ((text3.Length > 0) ? (num4 * 1.18f) : 0f);
			float num6 = (box.Bottom + box.Top + num5) / 2f;
			if (text3.Length > 0)
			{
				Line(canvas, text3, box, num6 - num4 * 1.18f / 2f, num4, color);
				num6 -= num4 * 1.18f;
			}
			Line(canvas, line, box, num6 - num2 * 1.18f / 2f, num2, color);
			break;
		}
		default:
			Lines(canvas, Filled(text, in reading, text2), box, box.Bottom, box.Top, num2, color);
			break;
		}
	}

	private static string Filled(string text, in PlacedReading reading, string clock)
	{
		return HudPlacedText.Fill(text, reading.Value, reading.Maximum, reading.Percent, clock);
	}

	private static void Split(string text, out string head, out string tail)
	{
		int num = HudPlacedText.FirstPlaceholder(text);
		head = ((num < 0) ? text : text.Substring(0, num)).Trim();
		tail = ((num < 0) ? "" : text.Substring(num).Trim());
	}

	private void Lines(HudCanvas canvas, string text, HudBox box, float bottom, float top, float px, Color colour)
	{
		if (text.Length != 0)
		{
			string[] array = text.Split('\n');
			float num = px * 1.18f;
			float num2 = (bottom + top + (float)(array.Length - 1) * num) / 2f;
			string[] array2 = array;
			foreach (string line in array2)
			{
				Line(canvas, line, box, num2, px, colour);
				num2 -= num;
			}
		}
	}

	private void Line(HudCanvas canvas, string line, HudBox box, float y, float px, Color colour)
	{
		float num = canvas.TextWidth(line, px);
		if (num > box.Width && box.Width > 0f)
		{
			px *= box.Width / num;
		}
		float anchorX = _placement.AnchorX;
		float x = box.Left + anchorX * box.Width;
		canvas.Text(line, x, y, px, colour, (!(anchorX <= 0f)) ? ((!(anchorX >= 1f)) ? HudAlign.Centre : HudAlign.Right) : HudAlign.Left);
	}
}
