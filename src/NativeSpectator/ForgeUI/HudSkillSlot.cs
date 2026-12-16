using System;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudSkillSlot : HudWidget
{
	private readonly Func<float> _remaining;

	private HudCanvas? _canvas;

	private bool _warm;

	private bool _denyPending;

	private bool _holds;

	private float _deniedAt = -10f;

	private readonly ProgressGauge _cooldown = new ProgressGauge();

	private readonly ProgressGauge _hold = new ProgressGauge();

	private readonly ProgressGauge _progress = new ProgressGauge();

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public float Cooldown { get; set; }

	public UIText Key { get; set; }

	public Sprite? Icon { get; set; }

	public UIText Label { get; set; } = UIText.Empty;

	public UIText Text { get; set; } = UIText.Empty;

	public Func<int>? Count { get; set; }

	public float Size { get; set; } = 76f;

	public float Cut { get; set; } = 12f;

	public bool ReadyFlash { get; set; } = true;

	public Color ActiveColour { get; set; } = UIKitColors.Orange;

	public float ActiveFill { get; set; } = 0.1f;

	public bool Active { get; set; }

	public Func<float>? Progress { get; set; }

	public UIText Note { get; set; } = UIText.Empty;

	public float HoldSeconds
	{
		get
		{
			if (!_holds)
			{
				return 0f;
			}
			return _hold.HoldSeconds;
		}
		set
		{
			_holds = value > 0f;
			if (_holds)
			{
				_hold.HoldSeconds = value;
			}
			else
			{
				_hold.Reset();
			}
		}
	}

	internal HudSkillSlot(Func<float> remaining, float cooldown, UIText key)
	{
		_remaining = remaining;
		Cooldown = cooldown;
		Key = key;
	}

	public bool Hold(bool down, float dt)
	{
		if (_holds)
		{
			return _hold.Hold(down, dt, Frame.GameTime);
		}
		return false;
	}

	public void Deny()
	{
		_denyPending = true;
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
		string text = Show(Key);
		string text2 = Show(Label);
		string text3 = Show(Text);
		string text4 = Show(Note);
		if (!_warm)
		{
			_warm = UIKitSprites.WarmPies(4);
		}
		float num = Math.Max(0f, _remaining());
		int num2 = ((Count == null) ? 1 : Count());
		bool flag = num > 0f;
		bool flag2 = num2 == 0;
		bool flag3 = !flag && !flag2;
		if (_denyPending)
		{
			_denyPending = false;
			_deniedAt = now;
		}
		_cooldown.Cooldown(num, Cooldown, now);
		float num3 = Math.Max(16f, Size) * unit;
		float cut = Math.Max(0f, Cut) * unit;
		float num4 = ((text2.Length > 0) ? (22f * unit) : 0f);
		float size = num3 + num4;
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		int item2 = tuple.Y;
		float num5 = ScreenMath.Span(item, num3) + num3 / 2f;
		float num6 = ScreenMath.Span(item2, size) + num4 + num3 / 2f;
		Color cockpit = UIKitColors.Cockpit;
		Color colour = (Active ? ActiveColour : cockpit);
		_canvas.Plate(num5, num6, num3, num3, cut, Active ? UIKitColors.Faded(ActiveColour, ActiveFill) : UIKitColors.Faded(UIKitColors.Plate, 0.35f));
		Color colour2 = (Active ? UIKitColors.Faded(ActiveColour, 0.95f) : (flag3 ? UIKitColors.Faded(cockpit, 0.45f) : UIKitColors.Faded(cockpit, 0.25f)));
		float num7 = now - _deniedAt;
		if (num7 < 0.3f)
		{
			colour2 = UIKitColors.Faded(UIKitColors.Red, 1f - num7 / 0.3f * 0.5f);
		}
		_canvas.Frame(num5, num6, num3, num3, cut, colour2);
		Color colour3 = ((flag || flag2) ? UIKitColors.Faded(colour, 0.38f) : UIKitColors.Faded(colour, 0.9f));
		float num8 = ((text.Length > 0) ? (num3 * 0.1f) : 0f);
		if (Icon != null)
		{
			_canvas.Icon(Icon, num5, num6 + num8, num3 * 0.5f, num3 * 0.5f, colour3);
		}
		else if (text3.Length > 0 && !flag)
		{
			_canvas.Text(text3, num5, num6, 16f, colour3, HudAlign.Centre, bold: true);
		}
		if (flag)
		{
			_canvas.Ring(_cooldown, num5, num6, num3 * 0.82f, UIKitColors.Faded(cockpit, 0.7f), Color.clear);
			_canvas.Text(_cooldown.Text, num5, num6, 30f, UIKitColors.Faded(cockpit, 0.95f), HudAlign.Centre, bold: true);
		}
		if (_holds && _hold.Running)
		{
			_canvas.Ring(_hold, num5, num6, num3 * 0.82f, UIKitColors.Faded(cockpit, 0.35f), Color.clear, disc: true);
		}
		float doneAge = _cooldown.DoneAge;
		if (ReadyFlash && doneAge >= 0f && doneAge < 0.15f)
		{
			_canvas.Frame(num5, num6, num3, num3, cut, UIKitColors.Faded(Color.white, 1f - doneAge / 0.15f));
		}
		if (text2.Length > 0)
		{
			_canvas.Text(text2, num5, num6 - num3 / 2f - 13f * unit, 13f, UIKitColors.Faded(cockpit, Active ? 0.95f : 0.72f), HudAlign.Centre);
		}
		if (Count != null)
		{
			_canvas.Text((num2 < 0) ? "∞" : NumberText.Count(num2), num5 + num3 / 2f - 6f * unit, num6 - num3 / 2f + 10f * unit, 14f, flag2 ? UIKitColors.Red : UIKitColors.Faded(cockpit, 0.9f), HudAlign.Right, bold: true);
		}
		float num9 = num6 - num3 / 2f;
		if (Progress != null)
		{
			float fraction;
			try
			{
				fraction = Progress();
			}
			catch (Exception ex)
			{
				fraction = -1f;
				Plugin.Error("ui-skill-slot-progress-failed", "Skill slot '" + base.Id + "' progress failed: " + ex);
				Progress = null;
			}
			_progress.Fraction(fraction, now);
			if (_progress.Running)
			{
				float fill = _progress.Fill;
				float y = num9 - 4f * unit;
				_canvas.Rect(num5, y, num3, 2f * unit, UIKitColors.Faded(cockpit, 0.13f));
				if (fill > 0f)
				{
					_canvas.Rect(num5 - num3 / 2f + num3 * fill / 2f, y, num3 * fill, 2f * unit, ActiveColour);
				}
			}
		}
		if (text4.Length > 0)
		{
			_canvas.Text(text4, num5 + num3 / 2f + 8f * unit, num6, 14f, Active ? ActiveColour : UIKitColors.Faded(cockpit, 0.72f));
		}
		if (text.Length > 0)
		{
			float cy = num9 + 6f * unit + 22f * unit / 2f;
			KeyCap.Draw(_canvas, num5, cy, KeyCap.Width(_canvas, text), 22f * unit, text, flag3 ? UIKitColors.Faded(UIKitColors.Accent, 0.9f) : UIKitColors.Faded(UIKitColors.Line, 0.6f), flag3 ? UIKitColors.Bright : UIKitColors.Faded(UIKitColors.Text, 0.45f), 0f, default(Color));
		}
		_canvas.End();
	}
}
