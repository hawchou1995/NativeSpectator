using System;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudKeyHint : HudWidget
{
	private const float KeyPx = 15f;

	private const float LabelPx = 16f;

	private const float Height = 22f;

	private const float Gap = 8f;

	private const float CapPad = 7f;

	private const float Reread = 1f;

	private readonly Func<string> _key;

	private HudCanvas? _canvas;

	private readonly ProgressGauge _hold = new ProgressGauge();

	private bool _holds;

	private string _keyName = "";

	private float _nextRead;

	private FamiliarFade? _fade;

	private float _lastTick = float.MinValue;

	private bool _usedPending;

	private bool _attentionPending;

	public Sprite? Icon { get; set; }

	public UIText Label { get; set; }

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

	public float Progress
	{
		get
		{
			if (!_holds)
			{
				return 0f;
			}
			return _hold.Held;
		}
	}

	internal HudKeyHint(Func<string> key, UIText label)
	{
		_key = key;
		Label = label;
	}

	public bool Hold(bool down, float dt)
	{
		if (_holds)
		{
			return _hold.Hold(down, dt, Frame.GameTime);
		}
		return false;
	}

	public void FadeWhenFamiliar(float idleSeconds = 30f, float fadedAlpha = 0.3f)
	{
		_fade = new FamiliarFade(idleSeconds, fadedAlpha);
	}

	public void Used()
	{
		_usedPending = true;
	}

	public void Attention()
	{
		_attentionPending = true;
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
		_nextRead = 0f;
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null || !_canvas.Begin())
		{
			return;
		}
		string text = Show(Label);
		if (now >= _nextRead)
		{
			_nextRead = now + 1f;
			string text2 = _key();
			if (text2 != _keyName)
			{
				_keyName = text2;
			}
		}
		float num = Math.Max(22f, TextWidth.Estimate(_keyName, 15f) + 14f);
		float num2 = ((text.Length > 0) ? TextWidth.Estimate(text, 16f) : 0f);
		float num3 = ((Icon != null) ? 30f : 0f);
		float size = num3 + num + ((num2 > 0f) ? (8f + num2) : 0f);
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		int item2 = tuple.Y;
		float num4 = ScreenMath.Span(item, size);
		float num5 = num4 + num3;
		float num6 = ScreenMath.Span(item2, 22f) + 11f;
		float cx = num5 + num / 2f;
		float progress = Progress;
		bool flag = progress > 0f;
		float num7 = 1f;
		if (_fade != null)
		{
			if (now - _lastTick > 0.25f)
			{
				_fade.Hidden();
			}
			if (_usedPending)
			{
				_usedPending = false;
				_fade.Used(now);
			}
			if (_attentionPending)
			{
				_attentionPending = false;
				_fade.Attention(now);
			}
			num7 = _fade.Update(now, dt, flag);
		}
		_lastTick = now;
		if (Icon != null)
		{
			_canvas.Icon(Icon, num4 + 11f, num6, 22f, 22f, UIKitColors.Faded(UIKitColors.Text, num7));
		}
		KeyCap.Draw(_canvas, cx, num6, num, 22f, _keyName, UIKitColors.Faded(flag ? UIKitColors.Accent : UIKitColors.Line, num7), UIKitColors.Faded((flag && progress > 0.5f) ? UIKitColors.OnAccent : UIKitColors.Bright, num7), progress, UIKitColors.Faded(UIKitColors.Accent, 0.85f * num7));
		if (num2 > 0f)
		{
			_canvas.Text(text, num5 + num + 8f, num6, 16f, UIKitColors.Faded(UIKitColors.Text, num7));
		}
		_canvas.End();
	}
}
