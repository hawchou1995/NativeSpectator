using System;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal sealed class ChatPlate : HudWidget
{
	private HudCanvas? _canvas;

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
		float alpha = ChatDock.Alpha;
		HudBox? plate;
		if (alpha > 0.01f)
		{
			plate = ChatDock.Plate;
			if (plate.HasValue)
			{
				HudBox valueOrDefault = plate.GetValueOrDefault();
				float unit = _canvas.Unit;
				Color accent = ChatDock.Accent;
				float num = (valueOrDefault.Left + valueOrDefault.Right) / 2f - HudScreen.CentreX;
				float y = (valueOrDefault.Bottom + valueOrDefault.Top) / 2f - HudScreen.CentreY;
				float num2 = valueOrDefault.Bottom - HudScreen.CentreY;
				float cut = 12f * unit;
				_canvas.Plate(num, y, valueOrDefault.Width, valueOrDefault.Height, cut, UIKitColors.Faded(UIKitColors.Plate, 0.8f * alpha));
				float num3 = Math.Min(valueOrDefault.Height - 4f * unit, 10f + ChatDock.Band - 2.5f);
				_canvas.Rect(num, num2 + num3 / 2f + unit, valueOrDefault.Width - 4f * unit, num3 - 2f * unit, UIKitColors.Faded(accent, 0.16f * alpha));
				_canvas.Rect(num, num2 + num3, valueOrDefault.Width - 24f * unit, unit, UIKitColors.Faded(accent, 0.55f * alpha));
				_canvas.Frame(num, y, valueOrDefault.Width, valueOrDefault.Height, cut, UIKitColors.Faded(UIKitColors.Bright, 0.95f * alpha));
				if (ChatDock.Stripe <= 0f)
				{
					_canvas.Rect(num - valueOrDefault.Width / 2f + 6.5f * unit, y, 3f * unit, valueOrDefault.Height - 12f * unit, UIKitColors.Faded(accent, 0.95f * alpha));
				}
				else
				{
					Bars(valueOrDefault.Left);
				}
				goto IL_022e;
			}
		}
		plate = ChatDock.Idle;
		if (plate.HasValue)
		{
			HudBox valueOrDefault2 = plate.GetValueOrDefault();
			Idle(valueOrDefault2, ChatDock.IdleAlpha, ChatDock.Accent);
		}
		goto IL_022e;
		IL_022e:
		_canvas.End();
	}

	private void Bars(float left)
	{
		float num = ChatDock.Stripe * _canvas.Unit;
		foreach (ChatDock.LineBar bar in ChatDock.Bars)
		{
			TextMeshPro text = bar.Text;
			if (!(text == null) && !text.WasCollected && text.renderer.enabled)
			{
				float a = text.color.a;
				if (!(a <= 0.01f))
				{
					_canvas.Rect(left - HudScreen.CentreX + num / 2f, (bar.Bottom + bar.Top) / 2f - HudScreen.CentreY, num, bar.Top - bar.Bottom, UIKitColors.Faded(bar.Colour, a));
				}
			}
		}
	}

	private void Idle(HudBox box, float alpha, Color accent)
	{
		float unit = _canvas.Unit;
		float num = box.Top - 5f;
		float num2 = box.Bottom + 10f + ChatDock.Band - 4f * unit;
		if (!(num - num2 < 4f * unit))
		{
			float y = (num + num2) / 2f - HudScreen.CentreY;
			float num3 = box.Left - HudScreen.CentreX;
			for (int i = 0; i < 5; i++)
			{
				float num4 = box.Width * (float)(5 - i) / 5f;
				_canvas.Rect(num3 + num4 / 2f, y, num4, num - num2, UIKitColors.Faded(UIKitColors.Plate, 0.14f * alpha));
			}
			if (ChatDock.Stripe <= 0f)
			{
				_canvas.Rect(num3 + 3.5f * unit, y, 2f * unit, num - num2, UIKitColors.Faded(accent, 0.7f * alpha));
			}
			else
			{
				Bars(box.Left);
			}
		}
	}
}
