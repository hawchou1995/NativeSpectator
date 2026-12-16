using System;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudArcGauge : HudWidget
{
	private const int Steps = 40;

	private readonly Func<float> _value;

	private readonly ArcSide _side;

	private HudCanvas? _canvas;

	private float _refillFrom;

	private float _refillStart = -1f;

	private float _refillSeconds;

	private float _shown = -1f;

	private float _criticalSince = -1f;

	private ArcFlare _flare;

	private string? _readoutRaw;

	private string _readoutText = "";

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public int Cells { get; set; }

	public int MaxCells { get; set; } = 40;

	public float Radius { get; set; } = 96f;

	public float Sweep { get; set; } = 72f;

	public float Thickness { get; set; } = 3.2f;

	public Color Colour { get; set; } = UIKitColors.Faded(UIKitColors.Cockpit, 0.9f);

	public int OuterTicks { get; set; }

	public bool InnerRing { get; set; }

	public Func<string>? EndReadout { get; set; }

	public Sprite? EndIcon { get; set; }

	public UIText? CriticalLabel { get; set; }

	public float WarnAt { get; set; } = 0.25f;

	public float CriticalAt { get; set; } = 0.15f;

	public bool HigherIsWorse { get; set; }

	public MeterPulse CriticalPulse { get; set; } = MeterPulse.FlashThenSteady;

	public Func<float>? Refilling { get; set; }

	public Func<bool>? Critical { get; set; }

	public float SteadyAlpha { get; set; } = 1f;

	public float FlareSeconds { get; set; } = 0.8f;

	internal HudArcGauge(Func<float> value, ArcSide side)
	{
		_value = value;
		_side = side;
	}

	public void Flare()
	{
		_flare.Flare(Frame.GameTime, FlareSeconds);
	}

	public void Refill(float seconds)
	{
		_refillFrom = Read();
		_refillStart = Frame.GameTime;
		_refillSeconds = Math.Max(0.05f, seconds);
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
		float unit = _canvas.Unit;
		float num = -1f;
		if (Refilling != null)
		{
			try
			{
				num = Refilling();
			}
			catch (Exception ex)
			{
				Plugin.Error("ui-arc-gauge-refill-failed", "Arc gauge '" + base.Id + "' refill failed: " + ex);
				Refilling = null;
			}
		}
		float num2;
		if (num >= 0f)
		{
			num2 = Ease.Clamp01(num);
		}
		else if (_refillStart >= 0f && now - _refillStart < _refillSeconds)
		{
			num2 = GaugeMath.Refill(_refillFrom, (now - _refillStart) / _refillSeconds);
		}
		else
		{
			_refillStart = -1f;
			num2 = Read();
		}
		bool refilling = num >= 0f || _refillStart >= 0f;
		_shown = ((_shown < 0f) ? num2 : Ease.Damp(_shown, num2, 16f, dt));
		num2 = _shown;
		MeterTone meterTone = MeterMath.Tone(num2, HigherIsWorse ? (1f - WarnAt) : WarnAt, HigherIsWorse ? (1f - CriticalAt) : CriticalAt, HigherIsWorse);
		if (Critical != null)
		{
			try
			{
				if (Critical())
				{
					meterTone = MeterTone.Critical;
				}
			}
			catch (Exception ex2)
			{
				Plugin.Error("ui-arc-gauge-critical-check-failed", "Arc gauge '" + base.Id + "' critical check failed: " + ex2);
				Critical = null;
			}
		}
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
		colour = UIKitColors.Faded(colour, GaugeMath.CriticalAlpha(CriticalPulse, (_criticalSince < 0f) ? (-1f) : (now - _criticalSince), now) * _flare.Alpha(meterTone, refilling, now, SteadyAlpha, FlareSeconds));
		Color color = UIKitColors.Faded(UIKitColors.Cockpit, 0.13f);
		float num3 = Radius * unit;
		float num4 = Thickness * unit;
		int num5 = GaugeMath.ArcCells(Cells, MaxCells);
		int num6 = ((num5 > 0) ? num5 : 40);
		float num7 = ((num5 > 0) ? Math.Min(3f, 0.25f * Sweep / (float)num6) : 0f);
		for (int i = 0; i < num6; i++)
		{
			float a = GaugeMath.ArcAngle(_side, Sweep, (float)i / (float)num6) + ((num5 > 0) ? (Sign() * num7 / 2f) : 0f);
			float a2 = GaugeMath.ArcAngle(_side, Sweep, (float)(i + 1) / (float)num6) - ((num5 > 0) ? (Sign() * num7 / 2f) : 0f);
			bool flag = ((num5 > 0) ? ((float)i < MathF.Round(num2 * (float)num5)) : (((float)i + 0.5f) / (float)num6 <= num2));
			Arc(a, a2, num3, flag ? colour : color, num4);
		}
		if (InnerRing)
		{
			float radius = num3 - num4 - 5f * unit;
			Color colour2 = UIKitColors.Faded(UIKitColors.Cockpit, 0.1f);
			for (int j = 0; j < 24; j++)
			{
				Arc(GaugeMath.ArcAngle(_side, Sweep, (float)j / 24f), GaugeMath.ArcAngle(_side, Sweep, (float)(j + 1) / 24f), radius, colour2, unit);
			}
		}
		int num8 = Math.Max(0, OuterTicks);
		if (num8 > 0)
		{
			Color colour3 = UIKitColors.Faded(UIKitColors.Cockpit, 0.38f);
			float num9 = num3 + num4 / 2f + 3f * unit;
			for (int k = 0; k < num8; k++)
			{
				float x = GaugeMath.ArcAngle(_side, Sweep, (num8 == 1) ? 0.5f : ((float)k / (float)(num8 - 1))) * ((float)Math.PI / 180f);
				_canvas.Line(MathF.Cos(x) * num9, MathF.Sin(x) * num9, MathF.Cos(x) * (num9 + 5f * unit), MathF.Sin(x) * (num9 + 5f * unit), unit, colour3);
			}
		}
		HudAlign align = ((_side != ArcSide.Right) ? HudAlign.Right : HudAlign.Left);
		if (EndReadout != null)
		{
			string text;
			try
			{
				text = EndReadout() ?? "";
			}
			catch (Exception ex3)
			{
				Plugin.Error("ui-arc-gauge-readout-failed", "Arc gauge '" + base.Id + "' readout failed: " + ex3);
				EndReadout = null;
				text = "";
			}
			if ((object)text != _readoutRaw)
			{
				_readoutRaw = text;
				_readoutText = ((text.Length > 0) ? NumberText.Tabular(text) : "");
			}
			if (_readoutText.Length > 0)
			{
				float x2 = (GaugeMath.ArcAngle(_side, Sweep, 0f) - Sign() * 6f) * ((float)Math.PI / 180f);
				float num10 = num3 + 12f * unit;
				_canvas.Text(_readoutText, MathF.Cos(x2) * num10, MathF.Sin(x2) * num10, 18f, colour, align, bold: true);
			}
		}
		if (EndIcon != null)
		{
			float x3 = (GaugeMath.ArcAngle(_side, Sweep, 1f) + Sign() * 7f) * ((float)Math.PI / 180f);
			float num11 = num3 + 10f * unit;
			_canvas.Icon(EndIcon, MathF.Cos(x3) * num11, MathF.Sin(x3) * num11, 14f * unit, 14f * unit, UIKitColors.Faded(colour, 0.8f));
		}
		if (meterTone == MeterTone.Critical && CriticalLabel != null)
		{
			string text2 = Show(CriticalLabel);
			if (text2.Length > 0)
			{
				_canvas.Text(text2, Sign() * (num3 + 16f * unit), 0f, 14f, colour, align, bold: true);
			}
		}
		_canvas.End();
	}

	private float Sign()
	{
		if (_side != ArcSide.Right)
		{
			return -1f;
		}
		return 1f;
	}

	private void Arc(float a0, float a1, float radius, Color colour, float thickness)
	{
		float x = a0 * ((float)Math.PI / 180f);
		float x2 = a1 * ((float)Math.PI / 180f);
		_canvas.Line(MathF.Cos(x) * radius, MathF.Sin(x) * radius, MathF.Cos(x2) * radius, MathF.Sin(x2) * radius, thickness, colour);
	}

	private float Read()
	{
		try
		{
			return Ease.Clamp01(_value());
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-arc-gauge-value-failed", "Arc gauge '" + base.Id + "' value failed: " + ex);
			return 0f;
		}
	}
}
