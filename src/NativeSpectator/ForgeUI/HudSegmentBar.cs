using System;
using UnityEngine;

namespace ForgeUI;

public sealed class HudSegmentBar : HudWidget
{
	private sealed class Measured
	{
		private string? _text;

		private float _px;

		private float _width;

		internal float Of(HudCanvas canvas, string text, float px, float u)
		{
			if (text.Length == 0)
			{
				return 0f;
			}
			if ((object)_text == text && _px == px * u)
			{
				return _width;
			}
			_text = text;
			_px = px * u;
			return _width = canvas.TextWidth(text, px, bold: true);
		}
	}

	private enum BandLook : byte
	{
		Flat,
		Lit,
		Hollow
	}

	private const int MaxSegments = 64;

	private readonly Func<float> _value;

	private readonly float[] _filledAt = new float[64];

	private HudCanvas? _canvas;

	private MeterTrail _trail;

	private MeterTrail _overlayTrail;

	private readonly SegmentBarMotion _motion = new SegmentBarMotion();

	private readonly SegmentBarMotion _overlayMotion = new SegmentBarMotion();

	private readonly LayerHits _overlayHits = new LayerHits();

	private readonly Measured _readoutWidth = new Measured();

	private readonly Measured _overlayWidth = new Measured();

	private bool _trailSet;

	private bool _overlayTrailSet;

	private int _lit = -1;

	private float _criticalSince = -1f;

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public int Segments { get; set; }

	public Func<float>? Overlay { get; set; }

	public int OverlaySegments { get; set; }

	public Func<bool>? OverlayShown { get; set; }

	public float OverlayReadoutMax { get; set; }

	public float OverlayReadoutPx { get; set; } = 20f;

	public Sprite? OverlayIcon { get; set; }

	public Func<float>? OverlayProgress { get; set; }

	public Func<float>? Under { get; set; }

	public int UnderSegments { get; set; } = 1;

	public Func<float>? Infection { get; set; }

	public Color InfectionColour { get; set; } = new Color(0.35f, 0.85f, 0.45f, 0.9f);

	public float UnderWarnAt { get; set; } = 0.5f;

	public float UnderCriticalAt { get; set; } = 0.25f;

	public Func<string>? Readout { get; set; }

	public float ReadoutMax { get; set; }

	public float EaseRate { get; set; } = 14f;

	public float FailAt { get; set; } = -1f;

	public float ReadoutPx { get; set; } = 26f;

	public float Width { get; set; } = 420f;

	public float Height { get; set; } = 12f;

	public float OverlayHeight { get; set; } = 3f;

	public float UnderHeight { get; set; } = 2f;

	public float Curve { get; set; }

	public float Skew { get; set; } = 6f;

	public float SegmentGap { get; set; } = 5f;

	public float Plate { get; set; }

	public bool Ruler { get; set; }

	public Color Colour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.86f);

	public Color OverlayColour { get; set; } = UIKitColors.Faded(UIKitColors.Cyan, 0.85f);

	public Color UnderColour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.8f);

	public float WarnAt { get; set; } = 0.4f;

	public float CriticalAt { get; set; } = 0.2f;

	public MeterPulse CriticalPulse { get; set; } = MeterPulse.FlashThenSteady;

	public bool Trail { get; set; } = true;

	internal HudSegmentBar(Func<float> value, int segments)
	{
		_value = value;
		Segments = segments;
	}

	public void RollUp()
	{
		_motion.RollUp();
		_overlayMotion.RollUp();
	}

	public void Restart()
	{
		_motion.Restart();
		_overlayMotion.Restart();
		_overlayHits.Restart();
		_trailSet = (_overlayTrailSet = false);
		_lit = -1;
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
		_trailSet = false;
		_lit = -1;
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		float unit = _canvas.Unit;
		int num = Math.Clamp(Segments, 1, 64);
		float num2 = Read(_value, "value");
		if (!_trailSet)
		{
			_trail.Reset(num2);
			_trailSet = true;
		}
		_trail.Update(num2, dt);
		MeterTone meterTone = ((!(CriticalAt < 0f)) ? MeterMath.Tone(num2, WarnAt, CriticalAt, higherIsWorse: false) : ((num2 <= WarnAt) ? MeterTone.Warn : MeterTone.Normal));
		_motion.Update(num2, dt, now, EaseRate, num, meterTone == MeterTone.Critical && CriticalPulse == MeterPulse.FlashOnLoss, FailAt, ReadoutMax);
		float shown = _motion.Shown;
		int num3 = (int)MathF.Ceiling(shown * (float)num - 0.001f);
		if (_lit >= 0)
		{
			for (int i = _lit; i < num3 && i < num; i++)
			{
				_filledAt[i] = now;
			}
		}
		_lit = num3;
		float num4 = ((Overlay != null) ? Read(Overlay, "overlay") : (-1f));
		float num5 = ((OverlayProgress != null) ? Read(OverlayProgress, "overlay progress", signed: true) : (-1f));
		float num6 = ((Under != null) ? Read(Under, "under") : (-1f));
		float num7 = ((Infection != null) ? Read(Infection, "infection") : 0f);
		bool flag = Overlay != null && (OverlayShown == null || ReadBool(OverlayShown));
		int num8 = Math.Clamp((OverlaySegments > 0) ? OverlaySegments : num, 1, 64);
		if (Overlay != null)
		{
			if (!_overlayTrailSet || !flag)
			{
				_overlayTrail.Reset(num4);
				_overlayTrailSet = true;
			}
			_overlayTrail.Update(num4, dt);
			_overlayHits.Update(num4, flag, now);
			_overlayMotion.Update(num4, dt, now, EaseRate, num8, critical: false, -1f, OverlayReadoutMax);
		}
		float num9 = ((Overlay != null) ? _overlayMotion.Shown : 0f);
		if (meterTone == MeterTone.Critical)
		{
			if (_criticalSince < 0f)
			{
				_criticalSince = now;
			}
		}
		else
		{
			_criticalSince = -1f;
		}
		Color colour = UIKitColors.Tone(meterTone, Colour);
		colour = UIKitColors.Faded(colour, GaugeMath.CriticalAlpha(CriticalPulse, (_criticalSince < 0f) ? (-1f) : (now - _criticalSince), now));
		if (_motion.Alarm > 0f)
		{
			colour = new Color(Mathf.Lerp(colour.r, 1f, _motion.Alarm * 0.7f), Mathf.Lerp(colour.g, 1f, _motion.Alarm * 0.7f), Mathf.Lerp(colour.b, 1f, _motion.Alarm * 0.7f), colour.a);
		}
		string text = ((Readout != null) ? Text(Readout, "readout") : ((ReadoutMax > 0f) ? _motion.Readout : ""));
		string text2 = ((flag && OverlayReadoutMax > 0f) ? _overlayMotion.Readout : "");
		float num10 = 22f * unit;
		float num11 = 16f * unit;
		float val = ((text2.Length > 0) ? (_overlayWidth.Of(_canvas, text2, OverlayReadoutPx, unit) + ((OverlayIcon != null) ? (num11 + 4f * unit) : 0f)) : 0f);
		float num12 = num10 + Math.Max(_readoutWidth.Of(_canvas, text, ReadoutPx, unit), val);
		float num13 = Width * unit;
		float num14 = Curve * unit;
		float num15 = Skew * unit;
		float num16 = SegmentGap * unit;
		float num17 = ((Overlay != null) ? (OverlayHeight + 2f) : 0f) + Height + ((Under != null) ? (4f + UnderHeight) : 0f) + (Ruler ? 7f : 0f);
		float num18 = Math.Max(num17, ReadoutPx) * unit;
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		int item2 = tuple.Y;
		float num19 = ScreenMath.Span(item, num12 + num13 + num12) + num12;
		float num20 = num19 + num13;
		float num21 = ScreenMath.Span(item2, num18 + num14) + num18 / 2f + num14;
		float num22 = num21 + num17 * unit / 2f;
		float num23 = num22 - (((Overlay != null) ? (OverlayHeight + 2f) : 0f) + Height / 2f) * unit;
		if (Plate > 0f)
		{
			_canvas.Plate((num19 + num20) / 2f, num21, num12 + num13 + num12 + 24f * unit, num18 + 14f * unit, 10f * unit, UIKitColors.Faded(UIKitColors.Plate, Ease.Clamp01(Plate)));
		}
		if (Overlay != null)
		{
			float num24 = OverlayHeight * unit;
			float centre = num22 - num24 / 2f;
			float left = num19 + num15;
			float span = num13 - num15;
			float gap = ((num8 == num) ? (num16 + num15) : num16);
			if (flag)
			{
				if (num4 <= 0f)
				{
					Band(left, centre, num24, num8, 0f, gap, num14, 0f, 1f, UIKitColors.Faded(UIKitColors.Red, 0.4f), BandLook.Flat, span);
					if (num5 > 0f)
					{
						Band(left, centre, num24, num8, 0f, gap, num14, 0f, Ease.Clamp01(num5), UIKitColors.Faded(OverlayColour, 0.5f), BandLook.Flat, span);
					}
				}
				else
				{
					Band(left, centre, num24, num8, 0f, gap, num14, 0f, num9, OverlayColour, BandLook.Flat, span);
					if (Trail && _overlayTrail.Trail > num9 + 0.002f)
					{
						Band(left, centre, num24, num8, 0f, gap, num14, num9, Math.Min(_overlayTrail.Trail, 1f), UIKitColors.Faded(Color.white, 0.55f), BandLook.Flat, span);
					}
					Band(left, centre, num24, num8, 0f, gap, num14, Math.Max(num9, _overlayTrail.Trail), 1f, UIKitColors.Faded(OverlayColour, 0.14f), BandLook.Flat, span);
				}
				float num25 = _overlayHits.Flash(now);
				if (num25 > 0f)
				{
					Band(left, centre, num24 + 2f * unit, num8, 0f, gap, num14, 0f, 1f, UIKitColors.Faded(Color.white, num25), BandLook.Flat, span);
				}
				if (text2.Length > 0)
				{
					Color colour2 = Color.Lerp(UIKitColors.Faded((num4 <= 0f) ? UIKitColors.Red : OverlayColour, 0.95f), Color.white, num25);
					float num26 = num19 - num10;
					float num27 = _canvas.Text(text2, num26, num23 - num14, OverlayReadoutPx, colour2, HudAlign.Right, bold: true);
					if (OverlayIcon != null)
					{
						_canvas.Icon(OverlayIcon, num26 - num27 - 4f * unit - num11 / 2f, num23 - num14, num11, num11, colour2);
					}
				}
			}
			num22 -= num24 + 2f * unit;
		}
		float num28 = Height * unit;
		float num29 = num22 - num28 / 2f;
		Color colour3 = UIKitColors.Tone(meterTone, Colour);
		Band(num19, num29, num28, num, num15, num16, num14, shown, 1f, colour3, BandLook.Hollow);
		if (Trail && _trail.Trail > shown + 0.002f)
		{
			Band(num19, num29, num28, num, num15, num16, num14, shown, Math.Min(_trail.Trail, 1f), UIKitColors.Faded((meterTone == MeterTone.Critical) ? UIKitColors.Red : UIKitColors.Orange, 0.8f), BandLook.Flat);
		}
		Band(num19, num29, num28, num, num15, num16, num14, 0f, shown, colour, BandLook.Lit);
		float num30 = (num13 - num16 * (float)(num - 1)) / (float)num;
		for (int j = 0; j < num; j++)
		{
			if (!(now - _filledAt[j] >= 0.08f))
			{
				float x = num19 + (float)j * (num30 + num16) + num30 / 2f;
				float y = num29 - GaugeMath.Droop(((float)j + 0.5f) / (float)num, num14);
				_canvas.Skew(x, y, num30, num28, Math.Min(num15, num30 / 2f), UIKitColors.Faded(Color.white, 0.7f));
			}
		}
		num22 -= num28;
		if (Ruler)
		{
			float num31 = num22 - 2f * unit;
			Color color = UIKitColors.Faded(UIKitColors.Cockpit, 0.15f);
			Color color2 = UIKitColors.Faded(UIKitColors.Cockpit, 0.38f);
			for (int k = 0; k <= 40; k++)
			{
				float num32 = (float)k / 40f;
				float num33 = num19 + num13 * num32;
				float num34 = GaugeMath.Droop(num32, num14);
				bool flag2 = k * num % 40 == 0;
				float num35 = (flag2 ? 4f : 2f) * unit;
				_canvas.Line(num33, num31 - num34, num33, num31 - num34 - num35, unit, flag2 ? color2 : color);
			}
			num22 -= 7f * unit;
		}
		if (Under != null)
		{
			num22 -= 4f * unit;
			float num36 = UnderHeight * unit;
			float centre2 = num22 - num36 / 2f;
			float span2 = num13 - num15;
			float num37 = Math.Max(UnderWarnAt, UnderCriticalAt + 0.001f);
			float t = 1f - Ease.Clamp01((num6 - UnderCriticalAt) / (num37 - UnderCriticalAt));
			Color colour4 = Color.Lerp(UnderColour, UIKitColors.Faded(UIKitColors.Red, UnderColour.a), t);
			int num38 = Math.Clamp(UnderSegments, 1, 64);
			float gap2 = ((num38 == num) ? (num16 + num15) : ((num38 > 1) ? num16 : 0f));
			Band(num19, centre2, num36, num38, 0f, gap2, num14, 0f, num6, colour4, BandLook.Flat, span2);
			Band(num19, centre2, num36, num38, 0f, gap2, num14, num6, 1f, UIKitColors.Faded(UIKitColors.Cockpit, 0.13f), BandLook.Flat, span2);
			if (num7 > 0f)
			{
				Band(num19, centre2, num36, num38, 0f, gap2, num14, 1f - num7, 1f, InfectionColour, BandLook.Flat, span2);
			}
		}
		Brackets(num19, num20, num21, num17 * unit + 6f * unit, num14, unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.45f));
		if (text.Length > 0)
		{
			_canvas.Text(text, num20 + num10, num23 - num14, ReadoutPx, UIKitColors.Faded(colour, 1f / Math.Max(0.01f, colour.a) * 0.95f), HudAlign.Left, bold: true);
		}
		_canvas.End();
	}

	private void Band(float left, float centre, float h, int count, float lean, float gap, float curve, float from, float to, Color colour, BandLook look, float span = 0f)
	{
		if (to <= from || colour.a <= 0f)
		{
			return;
		}
		float unit = _canvas.Unit;
		float num = (((span > 0f) ? span : (Width * unit)) - gap * (float)(count - 1)) / (float)count;
		for (int i = 0; i < count; i++)
		{
			float num2 = Math.Max(from * (float)count - (float)i, 0f);
			float num3 = Math.Min(to * (float)count - (float)i, 1f);
			if (num3 <= num2)
			{
				continue;
			}
			float num4 = centre - GaugeMath.Droop(((float)i + 0.5f) / (float)count, curve);
			if (look == BandLook.Hollow)
			{
				float num5 = left + (float)i * (num + gap) + num / 2f;
				float num6 = Math.Min(lean, num / 2f);
				_canvas.Skew(num5 + num * (num2 + num3 - 1f) / 2f, num4, num * (num3 - num2), h, Math.Min(num6, num * (num3 - num2) / 2f), UIKitColors.Faded(colour, 0.1f));
				Color colour2 = UIKitColors.Faded(colour, 0.5f);
				float num7 = num5 - num / 2f;
				float num8 = num5 + num / 2f;
				float num9 = num4 + h / 2f;
				float num10 = num4 - h / 2f;
				float num11 = num6 / 2f;
				_canvas.Line(num7 - num11, num10, num8 - num11, num10, unit, colour2);
				_canvas.Line(num7 + num11, num9, num8 + num11, num9, unit, colour2);
				_canvas.Line(num7 - num11, num10, num7 + num11, num9, unit, colour2);
				_canvas.Line(num8 - num11, num10, num8 + num11, num9, unit, colour2);
				continue;
			}
			float num12 = left + (float)i * (num + gap) + num * num2;
			float num13 = num * (num3 - num2);
			float num14 = Math.Min(lean, num13 / 2f);
			if (look == BandLook.Flat)
			{
				_canvas.Skew(num12 + num13 / 2f, num4, num13, h, num14, colour);
				continue;
			}
			Color colour3 = Color.Lerp(colour, Color.white, 0.3f);
			colour3.a = colour.a;
			Color colour4 = new Color(colour.r * 0.7f, colour.g * 0.7f, colour.b * 0.7f, colour.a);
			_canvas.Skew(num12 + num13 / 2f + num14 / 4f, num4 + h / 4f, num13, h / 2f, num14 / 2f, colour3);
			_canvas.Skew(num12 + num13 / 2f - num14 / 4f, num4 - h / 4f, num13, h / 2f, num14 / 2f, colour4);
			if (num13 > num14 + 2f * unit)
			{
				_canvas.Rect(num12 + num13 / 2f + num14 / 2f, num4 + h / 2f - 0.5f * unit, num13 - num14, unit, UIKitColors.Faded(Color.white, 0.45f * colour.a));
			}
		}
	}

	private void Brackets(float left, float right, float centre, float height, float curve, float u, Color colour)
	{
		float num = centre - curve;
		float num2 = height / 2f;
		float num3 = 14f * u;
		float num4 = 6f * u;
		_canvas.Line(left - num3 + num4, num + num2, left - num3, num, 1.4f * u, colour);
		_canvas.Line(left - num3, num, left - num3 + num4, num - num2, 1.4f * u, colour);
		_canvas.Line(right + num3 - num4, num + num2, right + num3, num, 1.4f * u, colour);
		_canvas.Line(right + num3, num, right + num3 - num4, num - num2, 1.4f * u, colour);
	}

	private float Read(Func<float> f, string what, bool signed = false)
	{
		try
		{
			float num = f();
			return (!signed) ? Ease.Clamp01(num) : (float.IsFinite(num) ? num : (-1f));
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-segment-bar-failed", "Segment bar '" + base.Id + "' " + what + " failed: " + ex);
			return signed ? (-1f) : 0f;
		}
	}

	private bool ReadBool(Func<bool> f)
	{
		try
		{
			return f();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-segment-bar-dim-check-failed", "Segment bar '" + base.Id + "' dim check failed: " + ex);
			return false;
		}
	}

	private string Text(Func<string> f, string what)
	{
		try
		{
			return f() ?? "";
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-segment-bar-failed", "Segment bar '" + base.Id + "' " + what + " failed: " + ex);
			return "";
		}
	}
}
