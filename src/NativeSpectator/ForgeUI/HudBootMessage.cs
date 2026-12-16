using System;
using UnityEngine;

namespace ForgeUI;

public sealed class HudBootMessage : HudWidget
{
	private readonly BootMessage _scene;

	private readonly Func<string, float, float> _measure;

	private HudCanvas? _canvas;

	private float _boot = -1f;

	private float _down = -1f;

	private bool _warmed;

	public BootMessageBeats Beats => _scene.Beats;

	internal HudBootMessage(BootMessageBeats beats, BootMessageLook look)
	{
		_scene = new BootMessage(beats, look);
		_measure = Measure;
		_scene.Measure = _measure;
	}

	public void Prepare(BootMessageWords words)
	{
		_scene.Prepare(words);
	}

	public void Play(float seconds)
	{
		_boot = seconds;
		_down = -1f;
	}

	public void PowerDown(float seconds)
	{
		_boot = -1f;
		_down = Math.Max(0f, seconds);
	}

	public void Stop()
	{
		_boot = (_down = -1f);
		if (base.Element.Visible)
		{
			base.Element.Visible = false;
		}
	}

	public bool Warm()
	{
		if (_warmed)
		{
			return true;
		}
		if (_canvas == null || base.Element.Root == null)
		{
			return false;
		}
		for (float num = 0f; num < _scene.Beats.Duration; num += 0.05f)
		{
			_scene.Build(num, -1f);
			Draw(_canvas);
		}
		for (float num2 = 0f; num2 < _scene.Beats.DownEnd; num2 += 0.05f)
		{
			_scene.Build(-1f, num2);
			Draw(_canvas);
		}
		_canvas.PrepareText();
		_canvas.Reserve();
		_warmed = true;
		return true;
	}

	private float Measure(string text, float px)
	{
		float num = ((_canvas != null) ? _canvas.TextWidth(text, px) : 0f);
		if (!(num > 0f))
		{
			return BootMessage.TextWidth(text, px);
		}
		return num;
	}

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
		_warmed = false;
	}

	internal override void Prepare(HudElement hud, float now)
	{
		_scene.Build(_boot, _down);
		bool flag = _scene.Count > 0;
		if (hud.Visible != flag)
		{
			hud.Visible = flag;
		}
		if (flag)
		{
			HudSlot slot = hud.Slot;
			if (Math.Abs(slot.Width - _scene.Width) > 0.5f || Math.Abs(slot.Height - _scene.Height) > 0.5f)
			{
				hud.Resize(_scene.Width, _scene.Height);
			}
		}
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas != null && _scene.Count > 0)
		{
			Draw(_canvas);
		}
	}

	private void Draw(HudCanvas canvas)
	{
		if (!canvas.Begin())
		{
			return;
		}
		for (int i = 0; i < _scene.Count; i++)
		{
			ref BootMessageItem reference = ref _scene.Items[i];
			HudColour colour = reference.Colour;
			Color colour2 = new Color(colour.R, colour.G, colour.B, colour.A);
			switch (reference.Kind)
			{
			case BootMessageItemKind.Rect:
				canvas.Rect(reference.X, reference.Y, reference.W, reference.H, colour2);
				break;
			case BootMessageItemKind.Cell:
				canvas.Cell(reference.X, reference.Y, reference.W, reference.H, colour2);
				break;
			case BootMessageItemKind.Line:
				canvas.Line(reference.X, reference.Y, reference.W, reference.H, reference.T, colour2);
				break;
			case BootMessageItemKind.Plate:
				canvas.Plate(reference.X, reference.Y, reference.W, reference.H, reference.T, colour2);
				break;
			default:
				canvas.Text(reference.Text, reference.X, reference.Y, reference.Px, colour2, (HudAlign)reference.Align, reference.Bold);
				break;
			}
		}
		canvas.End();
	}
}
