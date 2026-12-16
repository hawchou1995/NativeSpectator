using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

public sealed class HudSilhouette : HudWidget
{
	private readonly Sprite?[] _layers;

	private readonly float[] _damage;

	private readonly float[] _flashAt;

	private readonly DamageShares _shares;

	private HudCanvas? _canvas;

	internal override UIKitFont DefaultFont => UIKitFont.Tech;

	public float Size { get; set; } = 124f;

	public Sprite? Center { get; set; }

	public UIText CenterLabel { get; set; } = UIText.Empty;

	public bool TickRing { get; set; }

	public UIText Caption { get; set; } = UIText.Empty;

	internal HudSilhouette(IReadOnlyList<Sprite?> layers)
	{
		_layers = new Sprite[layers.Count];
		for (int i = 0; i < layers.Count; i++)
		{
			_layers[i] = layers[i];
		}
		_damage = new float[_layers.Length];
		_shares = new DamageShares(_layers.Length);
		_flashAt = new float[_layers.Length];
		for (int j = 0; j < _flashAt.Length; j++)
		{
			_flashAt[j] = -10f;
		}
	}

	public void Set(int layer, float damage)
	{
		if ((uint)layer < (uint)_damage.Length)
		{
			_damage[layer] = Ease.Clamp01(damage);
		}
	}

	public void Flash(int layer)
	{
		if ((uint)layer < (uint)_flashAt.Length)
		{
			_flashAt[layer] = Frame.GameTime;
		}
	}

	public void Hit(int layer, float amount, float loss)
	{
		_shares.Add(layer, amount);
		Flash(layer);
		for (int i = 0; i < _damage.Length; i++)
		{
			_damage[i] = _shares.Shown(i, loss);
		}
	}

	public void Hit(float azimuth, float amount, float loss)
	{
		Hit(Bearing.Quadrant(azimuth), amount, loss);
	}

	public void Reset()
	{
		_shares.Reset();
		Array.Clear(_damage, 0, _damage.Length);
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
		float num = Size * unit;
		float num2 = (TickRing ? (num / 2f + 13f * unit) : (num / 2f));
		string text = Show(Caption);
		float num3 = 2f * num2;
		(int X, int Y) tuple = HudFlow.Of(hud);
		int item = tuple.X;
		int item2 = tuple.Y;
		float num4 = ScreenMath.Span(item, num3) + num3 / 2f;
		float num5 = ScreenMath.Span(item2, num3 + ((text.Length > 0) ? (16f * unit) : 0f)) + num3 / 2f;
		if (TickRing)
		{
			Color color = UIKitColors.Faded(UIKitColors.Cockpit, 0.15f);
			Color color2 = UIKitColors.Faded(UIKitColors.Cockpit, 0.38f);
			for (int i = 0; i < 72; i++)
			{
				bool flag = i % 9 == 0;
				float x = (float)i * 5f * ((float)Math.PI / 180f);
				float num6 = num / 2f + 4f * unit;
				float num7 = num6 + (flag ? 9f : 4f) * unit;
				_canvas.Line(num4 + MathF.Cos(x) * num6, num5 + MathF.Sin(x) * num6, num4 + MathF.Cos(x) * num7, num5 + MathF.Sin(x) * num7, unit, flag ? color2 : color);
			}
		}
		for (int j = 0; j < _layers.Length; j++)
		{
			Sprite sprite = _layers[j];
			if (!(sprite == null))
			{
				Color colour = GaugeMath.DamageBand(_damage[j]) switch
				{
					0 => UIKitColors.Faded(UIKitColors.Cockpit, 0.55f),
					1 => UIKitColors.Faded(UIKitColors.Amber, 0.85f),
					_ => UIKitColors.Faded(UIKitColors.Red, 0.95f),
				};
				_canvas.Icon(sprite, num4, num5, num, num, colour);
				float num8 = now - _flashAt[j];
				if (num8 < 0.4f)
				{
					_canvas.Icon(sprite, num4, num5, num * 1.04f, num * 1.04f, UIKitColors.Faded(UIKitColors.Red, 0.9f * (1f - num8 / 0.4f)));
				}
			}
		}
		string text2 = Show(CenterLabel);
		if (Center != null)
		{
			_canvas.Icon(Center, num4, num5 + ((text2.Length > 0) ? (6f * unit) : 0f), 48f * unit, 48f * unit, UIKitColors.Faded(UIKitColors.Orange, 0.95f));
		}
		if (text2.Length > 0)
		{
			_canvas.Text(text2, num4, num5 - 26f * unit, 14f, UIKitColors.Faded(UIKitColors.Cockpit, 0.82f), HudAlign.Centre, bold: true);
		}
		if (text.Length > 0)
		{
			_canvas.Text(text, num4, num5 + num2 + 10f * unit, 14f, UIKitColors.Faded(UIKitColors.Cockpit, 0.7f), HudAlign.Centre);
		}
		_canvas.End();
	}
}
