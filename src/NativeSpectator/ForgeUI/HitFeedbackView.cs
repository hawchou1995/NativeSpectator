using UnityEngine;

namespace ForgeUI;

internal sealed class HitFeedbackView : HudWidget
{
	private HudCanvas? _canvas;

	private bool _drawn;

	internal override void Build(HudElement hud)
	{
		_canvas = new HudCanvas(hud);
	}

	internal override void Tick(HudElement hud, float now, float dt)
	{
		if (_canvas == null)
		{
			return;
		}
		HitFeedbackStyle live = HitFeedbacks.Live;
		if (live == null || hud.HalfWidth <= 0f)
		{
			if (_drawn && _canvas.Begin())
			{
				_canvas.End();
				_drawn = false;
			}
			return;
		}
		HitFeedbackBook book = HitFeedbacks.Book;
		book.Tick(now);
		if (!_canvas.Begin())
		{
			return;
		}
		_drawn = true;
		ClipTransform clip;
		Vector3 eye;
		bool flag = WorldView.Read(out clip, out eye);
		float halfWidth = hud.HalfWidth;
		float halfHeight = hud.HalfHeight;
		if (live.Numbers)
		{
			FloatingNumbers numbers = book.Numbers;
			for (int i = 0; i < numbers.Capacity; i++)
			{
				ref readonly FloatingNumbers.Number reference = ref numbers[i];
				if (!reference.Used)
				{
					continue;
				}
				float x = reference.X;
				float y = reference.Y;
				if (reference.World)
				{
					if (!flag || !Project(in clip, reference.X, reference.Y, reference.Z, halfWidth, halfHeight, out x, out y))
					{
						continue;
					}
					x += 14f;
					y += 6f;
				}
				numbers.Motion(in reference, now, out var rise, out var fade);
				Color colour = ((reference.Kind == HitKind.Kill) ? live.KillColour : ((reference.Kind == HitKind.Critical) ? live.CriticalColour : live.NumberColour));
				_canvas.Text(NumberText.Damage(reference.Amount), x, y + rise * live.Rise, live.NumberPx, UIKitColors.Faded(colour, 0.9f * (1f - Ease.InCubic(fade))), HudAlign.Left, reference.Kind != HitKind.Hit);
			}
		}
		if (live.KillMark && flag)
		{
			for (int j = 0; j < 4; j++)
			{
				ref HitFeedbackBook.Kill reference2 = ref book.Marks[j];
				if (reference2.Used && Project(in clip, reference2.X, reference2.Y, reference2.Z, halfWidth, halfHeight, out var x2, out var y2))
				{
					DrawKill(_canvas, x2, y2, Ease.Clamp01((now - reference2.Born) / 0.35f), live.KillColour);
				}
			}
		}
		if (live.KillConfirm)
		{
			float num = now - book.LastKill;
			if (num < 0.3f)
			{
				DrawConfirm(_canvas, num / 0.3f, live.KillColour);
			}
		}
		if (live.HitMarker)
		{
			float num2 = book.PulseProgress(now);
			if (num2 >= 0f && num2 < 1f)
			{
				DrawMarker(_canvas, book.PulseKind, num2, live);
			}
		}
		_canvas.End();
	}

	private static bool Project(in ClipTransform clip, float wx, float wy, float wz, float hw, float hh, out float x, out float y)
	{
		x = (y = 0f);
		if (!clip.ToViewport(wx, wy, wz, out var viewportX, out var viewportY))
		{
			return false;
		}
		if (viewportX < -0.05f || viewportX > 1.05f || viewportY < -0.05f || viewportY > 1.05f)
		{
			return false;
		}
		(x, y) = ScreenMath.ViewportToHud(viewportX, viewportY, hw, hh);
		return true;
	}

	private static void DrawKill(HudCanvas canvas, float x, float y, float t, Color kill)
	{
		float num = 11f * (1f - 0.6f * Ease.InCubic(t));
		Color colour = ((t < 0.2f) ? UIKitColors.Faded(UIKitColors.Bright, 0.9f) : UIKitColors.Faded(kill, 0.75f * (1f - t)));
		canvas.Line(x, y + num, x + num, y, 1.5f, colour);
		canvas.Line(x + num, y, x, y - num, 1.5f, colour);
		canvas.Line(x, y - num, x - num, y, 1.5f, colour);
		canvas.Line(x - num, y, x, y + num, 1.5f, colour);
		canvas.Sprite(UIKitSprites.Pixel, x, y, 3f, 3f, colour, 45f);
	}

	private static void DrawConfirm(HudCanvas canvas, float t, Color kill)
	{
		Color colour = UIKitColors.Faded(kill, 0.85f * (1f - Ease.InCubic(t)));
		canvas.Line(22.5f, 9.5f, 31.5f, 18.5f, 1.5f, colour);
		canvas.Line(20.5f, 18.5f, 29.5f, 9.5f, 1.5f, colour);
	}

	private static void DrawMarker(HudCanvas canvas, HitKind kind, float t, HitFeedbackStyle style)
	{
		bool flag = kind == HitKind.Kill;
		Color colour = ((kind == HitKind.Critical) ? style.CriticalColour : (flag ? style.KillColour : style.MarkerColour));
		colour = UIKitColors.Faded(colour, 1f - Ease.InCubic(t));
		float num = (flag ? 12f : 9f) + Ease.OutCubic(t) * (flag ? 10f : 5f);
		float num2 = num + (flag ? 13f : 9f);
		for (int i = 0; i < 4; i++)
		{
			float num3 = (((i & 1) == 0) ? (-1f) : 1f);
			float num4 = (((i & 2) == 0) ? (-1f) : 1f);
			canvas.Line(num3 * num * 0.70710677f, num4 * num * 0.70710677f, num3 * num2 * 0.70710677f, num4 * num2 * 0.70710677f, flag ? 3f : 2f, colour);
		}
	}
}
