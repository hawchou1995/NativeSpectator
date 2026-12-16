using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeUI;

public sealed class HudTimeline : HudWidget
{
	private const float Button = 34f;

	private const float TextPx = 20f;

	private const float SmallPx = 16f;

	private const float LaneRow = 20f;

	private const float LanePx = 14f;

	private const float TipRow = 32f;

	private const float SeekEverySeconds = 0.1f;

	private static readonly Color Track = new Color(0.871f, 0.886f, 0.875f, 0.22f);

	private HudCanvas? _canvas;

	private bool _dragging;

	private uint _dragMs;

	private uint _lastSentMs = uint.MaxValue;

	private float _lastSent;

	private uint _clockSeconds = uint.MaxValue;

	private uint _clockDuration = uint.MaxValue;

	private uint _clockWidthFor = uint.MaxValue;

	private float _clockWidth;

	private string _clock = "";

	private readonly string[] _speedTexts = new string[8];

	private float[] _speedsShown = Array.Empty<float>();

	private readonly Func<int, uint> _markTime;

	public uint DurationMs { get; set; }

	public uint PositionMs { get; set; }

	public bool Playing { get; set; }

	public float Speed { get; set; } = 1f;

	public float[] Speeds { get; set; } = new float[6] { 0.25f, 0.5f, 1f, 2f, 4f, 8f };

	public List<TimelineMark> Marks { get; } = new List<TimelineMark>();

	public List<TimelineSpan> Spans { get; } = new List<TimelineSpan>();

	public string[] Lanes { get; set; } = Array.Empty<string>();

	public Action<uint>? Seek { get; set; }

	public bool SeekOnReleaseOnly { get; set; }

	public Action<uint>? SeekMark { get; set; }

	public Action? PlayPause { get; set; }

	public Action<int>? Step { get; set; }

	public Action<float>? SpeedChosen { get; set; }

	public Action<int>? Skip { get; set; }

	public int SkipMs { get; set; } = 5000;

	public Action<int>? JumpMark { get; set; }

	public string PreviousLabel { get; set; } = "<";

	public string NextLabel { get; set; } = ">";

	public Color? Backing { get; set; }

	public bool Bare { get; set; }

	public Color Colour { get; set; } = UIKitColors.Accent;

	private int LaneCount
	{
		get
		{
			string[] lanes = Lanes;
			return Math.Min((lanes != null) ? lanes.Length : 0, 3);
		}
	}

	private float BandHeight => 136f + (float)Math.Max(0, LaneCount - 1) * 20f;

	public float Height => BandHeight + UIKit.SafeMargin;

	public bool Busy { get; private set; }

	internal HudTimeline()
	{
		_markTime = (int i) => Marks[i].TimeMs;
	}

	public void CancelDrag()
	{
		_dragging = false;
		Busy = false;
	}

	internal override void Build(HudElement hud)
	{
		hud.Effects = false;
		_canvas = new HudCanvas(hud);
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		if (!HudPointer.ScreenBounds(hud, out var left, out var bottom, out var right, out var top))
		{
			_canvas.End();
			return;
		}
		float bandHeight = BandHeight;
		int laneCount = LaneCount;
		float num = 0f;
		for (int i = 0; i < laneCount; i++)
		{
			num = Math.Max(num, _canvas.TextWidth(Lanes[i], 14f) + 14f);
		}
		float num2 = bottom + UIKit.SafeMargin;
		float x = (left + right) / 2f;
		float y = num2 + bandHeight / 2f;
		float num3 = right - left - UIKit.SafeMargin * 2f;
		float num4 = left + UIKit.SafeMargin + 16f;
		float num5 = num4 + num;
		float num6 = num3 - 32f - num;
		float y2 = num2 + 32f;
		float num7 = ((laneCount == 0) ? (num2 + 70f) : (num2 + bandHeight - 32f - 22f - (float)laneCount * 20f));
		Busy = HudPointer.Over(hud, x, y, num3, bandHeight) || _dragging;
		if (!Bare)
		{
			_canvas.Plate(x, y, num3, bandHeight, 12f, Backing ?? UIKitColors.Shade);
			_canvas.Frame(x, y, num3, bandHeight, 12f, UIKitColors.Faded(UIKitColors.Line, 0.5f));
		}
		uint num8 = (_dragging ? _dragMs : PositionMs);
		float num9 = TimelineMath.Fraction(num8, DurationMs);
		_canvas.Rect(num5 + num6 / 2f, num7, num6, 4f, Track);
		if (num9 > 0f)
		{
			_canvas.Rect(num5 + num6 * num9 / 2f, num7, num6 * num9, 4f, Colour);
		}
		foreach (TimelineSpan span in Spans)
		{
			float num10 = num5 + TimelineMath.Fraction(span.FromMs, DurationMs) * num6;
			float num11 = num5 + TimelineMath.Fraction(span.ToMs, DurationMs) * num6;
			if (num11 > num10)
			{
				_canvas.Rect((num10 + num11) / 2f, num7 - 6f, num11 - num10, 3f, span.Colour);
			}
		}
		for (int j = 0; j < laneCount; j++)
		{
			_canvas.Text(Lanes[j], num4, LaneY(num7, j, laneCount), 14f, UIKitColors.Faded(UIKitColors.Text, 0.75f));
		}
		float num12 = ((laneCount > 0) ? (LaneY(num7, 0, laneCount) + 10f) : (num7 + 14f));
		bool flag = HudPointer.Over(hud, num5 + num6 / 2f, (num7 - 14f + num12) / 2f, num6 + 16f, num12 - num7 + 14f);
		HudPointer.Position(hud, out var x2, out top);
		int num13 = ((flag && !_dragging) ? TimelineMath.NearestMark(x2, num5, num6, DurationMs, Marks.Count, _markTime, 6f) : (-1));
		for (int k = 0; k < Marks.Count; k++)
		{
			TimelineMark timelineMark = Marks[k];
			float x3 = num5 + TimelineMath.Fraction(timelineMark.TimeMs, DurationMs) * num6;
			bool flag2 = k == num13;
			if (laneCount == 0)
			{
				_canvas.Rect(x3, num7 + (flag2 ? 11f : 8f), flag2 ? 5f : 3f, flag2 ? 14f : 9f, timelineMark.Colour);
			}
			else
			{
				Shape(timelineMark.Shape, x3, LaneY(num7, timelineMark.Lane, laneCount), flag2 ? 18f : 13f, timelineMark.Colour);
			}
		}
		float x4 = num5 + num6 * num9;
		_canvas.Rect(x4, num7, 4f, 20f, UIKitColors.Bright);
		if (num13 >= 0)
		{
			TimelineMark timelineMark2 = Marks[num13];
			float value = num5 + TimelineMath.Fraction(timelineMark2.TimeMs, DurationMs) * num6;
			string text = ((timelineMark2.Label.Length > 0) ? (timelineMark2.Label + "  " + TimelineMath.Clock(timelineMark2.TimeMs)) : TimelineMath.Clock(timelineMark2.TimeMs));
			float num14 = Math.Min(_canvas.TextWidth(text, 16f) + 20f, num6);
			float num15 = Math.Clamp(value, num5 + num14 / 2f, num5 + num6 - num14 / 2f);
			float y3 = num2 + bandHeight - 16f;
			_canvas.Plate(num15, y3, num14, 28f, 6f, Backing ?? UIKitColors.Shade);
			_canvas.Rect(num15 - num14 / 2f + 1.5f, y3, 3f, 28f, timelineMark2.Colour);
			_canvas.Text(_canvas.FitText(text, 16f, bold: false, num14 - 20f), num15, y3, 16f, UIKitColors.Bright, HudAlign.Centre);
		}
		if (HudPointer.Pressed && flag)
		{
			if (num13 >= 0)
			{
				if (SeekMark != null)
				{
					SeekMark(Marks[num13].TimeMs);
				}
				else
				{
					Send(Marks[num13].TimeMs, now, force: true);
				}
			}
			else
			{
				_dragging = true;
				_dragMs = TimelineMath.At(x2, num5, num6, DurationMs);
				if (!SeekOnReleaseOnly)
				{
					Send(_dragMs, now, force: true);
				}
			}
		}
		if (_dragging && !HudPointer.Shown)
		{
			CancelDrag();
		}
		if (_dragging)
		{
			if (HudPointer.Held)
			{
				_dragMs = TimelineMath.At(x2, num5, num6, DurationMs);
				if (!SeekOnReleaseOnly)
				{
					Send(_dragMs, now, force: false);
				}
			}
			else
			{
				_dragging = false;
				Send(_dragMs, now, force: true);
			}
		}
		float y4 = UnityEngine.Input.mouseScrollDelta.y;
		if (Busy && HudPointer.Shown && y4 != 0f && !_dragging)
		{
			Send((uint)Math.Clamp(PositionMs + (long)Math.Round(y4) * 1000, 0L, DurationMs), now, force: true);
		}
		float num16 = num4 + 17f;
		if (Skip != null)
		{
			if (Pressable(hud, num16, y2))
			{
				Skip(-SkipMs);
			}
			_canvas.Text("-" + SkipMs / 1000, num16, y2, 16f, UIKitColors.Text, HudAlign.Centre, bold: true);
			num16 += 44f;
		}
		if (Pressable(hud, num16, y2))
		{
			Step?.Invoke(-1);
		}
		_canvas.Rect(num16 - 8f, y2, 3f, 14f, UIKitColors.Text);
		_canvas.Sprite(UIKitSprites.Arrow(ArrowDirection.Left), num16 + 3f, y2, 14f, 14f, UIKitColors.Text);
		num16 += 44f;
		if (Pressable(hud, num16, y2))
		{
			PlayPause?.Invoke();
		}
		if (Playing)
		{
			_canvas.Rect(num16 - 5f, y2, 5f, 16f, Colour);
			_canvas.Rect(num16 + 5f, y2, 5f, 16f, Colour);
		}
		else
		{
			_canvas.Sprite(UIKitSprites.Arrow(ArrowDirection.Right), num16 + 1f, y2, 18f, 18f, Colour);
		}
		num16 += 44f;
		if (Pressable(hud, num16, y2))
		{
			Step?.Invoke(1);
		}
		_canvas.Sprite(UIKitSprites.Arrow(ArrowDirection.Right), num16 - 3f, y2, 14f, 14f, UIKitColors.Text);
		_canvas.Rect(num16 + 8f, y2, 3f, 14f, UIKitColors.Text);
		if (Skip != null)
		{
			num16 += 44f;
			if (Pressable(hud, num16, y2))
			{
				Skip(SkipMs);
			}
			_canvas.Text("+" + SkipMs / 1000, num16, y2, 16f, UIKitColors.Text, HudAlign.Centre, bold: true);
		}
		uint num17 = num8 / 1000;
		if (num17 != _clockSeconds || DurationMs != _clockDuration)
		{
			_clockSeconds = num17;
			_clockDuration = DurationMs;
			_clock = TimelineMath.Clock(num8) + " / " + TimelineMath.Clock(DurationMs);
		}
		float num18 = num16 + 17f + 18f;
		_canvas.Text(_clock, num18, y2, 20f, UIKitColors.Bright, HudAlign.Left, bold: true);
		if (JumpMark != null)
		{
			if (_clockWidthFor != DurationMs)
			{
				_clockWidthFor = DurationMs;
				_clockWidth = _canvas.TextWidth(TimelineMath.Clock(DurationMs) + " / " + TimelineMath.Clock(DurationMs), 20f, bold: true);
			}
			float left2 = num18 + Math.Max(_clockWidth, _canvas.TextWidth(_clock, 20f, bold: true)) + 24f;
			if (TextButton(ref left2, y2, PreviousLabel))
			{
				JumpMark(-1);
			}
			if (TextButton(ref left2, y2, NextLabel))
			{
				JumpMark(1);
			}
		}
		float[] array = Speeds ?? Array.Empty<float>();
		if (array != _speedsShown)
		{
			_speedsShown = array;
			for (int l = 0; l < array.Length && l < _speedTexts.Length; l++)
			{
				_speedTexts[l] = TimelineMath.Speed(array[l]);
			}
		}
		float right2 = num5 + num6;
		for (int num19 = Math.Min(array.Length, _speedTexts.Length) - 1; num19 >= 0; num19--)
		{
			bool flag3 = Math.Abs(array[num19] - Speed) < 0.001f;
			if (_canvas.Button(ref right2, y2, _speedTexts[num19], flag3, UIKitColors.Accent) && !flag3)
			{
				SpeedChosen?.Invoke(array[num19]);
			}
		}
		_canvas.End();
	}

	private bool Pressable(HudElement hud, float x, float y)
	{
		bool over = HudPointer.Hover(hud, x, y, 34f, 34f);
		_canvas.Plate(x, y, 34f, 34f, 8f, UIKitColors.Shade);
		_canvas.Pointed(x, y, 34f, 34f, 8f, UIKitColors.Accent, over, HudPointer.PressedOn(hud, x, y, 34f, 34f), selected: false);
		return HudPointer.Click(hud, x, y, 34f, 34f);
	}

	private bool TextButton(ref float left, float y, string text)
	{
		float right = left + _canvas.ButtonWidth(text);
		left = right + 10f;
		return _canvas.Button(ref right, y, text, on: false, UIKitColors.Accent);
	}

	private static float LaneY(float barY, int lane, int lanes)
	{
		return barY + 14f + (float)(lanes - 1 - Math.Clamp(lane, 0, lanes - 1)) * 20f;
	}

	private void Shape(TimelineShape shape, float x, float y, float size, Color colour)
	{
		HudCanvas canvas = _canvas;
		float num = size * 0.4f;
		switch (shape)
		{
		case TimelineShape.Triangle:
			canvas.Sprite(UIKitSprites.Arrow(ArrowDirection.Down), x, y, size, size, colour);
			break;
		case TimelineShape.Cross:
			canvas.Line(x - num, y - num, x + num, y + num, 2f, colour);
			canvas.Line(x - num, y + num, x + num, y - num, 2f, colour);
			break;
		case TimelineShape.Plus:
			canvas.Rect(x, y, size * 0.8f, 2.5f, colour);
			canvas.Rect(x, y, 2.5f, size * 0.8f, colour);
			break;
		case TimelineShape.Diamond:
			canvas.Sprite(UIKitSprites.Pixel, x, y, size * 0.6f, size * 0.6f, colour, 45f);
			break;
		case TimelineShape.Square:
			canvas.Rect(x, y, size * 0.6f, size * 0.6f, colour);
			break;
		default:
			canvas.Rect(x, y, 3f, size, colour);
			break;
		}
	}

	private void Send(uint ms, float now, bool force)
	{
		if (!force && (ms == _lastSentMs || now - _lastSent < 0.1f))
		{
			return;
		}
		_lastSentMs = ms;
		_lastSent = now;
		try
		{
			Seek?.Invoke(ms);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-time-bar-seek-failed", "Time bar '" + base.Id + "' seek failed: " + ex);
		}
	}
}
