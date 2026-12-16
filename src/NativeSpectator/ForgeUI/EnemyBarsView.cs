using UnityEngine;

namespace ForgeUI;

internal sealed class EnemyBarsView : HudWidget
{
	private const float Width = 56f;

	private const float Height = 3f;

	private const float Lean = 2f;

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
		if (!EnemyHealthBars.Prepare(now, dt, out EnemyHealthBarStyle style, out ClipTransform clip, out Vector3 eye) || hud.HalfWidth <= 0f || !style.Bars)
		{
			if (_drawn && _canvas.Begin())
			{
				_canvas.End();
				_drawn = false;
			}
		}
		else
		{
			if (!_canvas.Begin())
			{
				return;
			}
			_drawn = true;
			EnemyBarBook book = EnemyHealthBars.Book;
			float halfWidth = hud.HalfWidth;
			float halfHeight = hud.HalfHeight;
			float num = style.Range * style.Range;
			for (int i = 0; i < 12; i++)
			{
				ref EnemyBarBook.Bar reference = ref book.Bars[i];
				if (reference.Used && reference.InSight && EnemyHealthBars.Tracked(i))
				{
					Vector3 vector = EnemyHealthBars.Anchor(i);
					float num2 = vector.x - eye.x;
					float num3 = vector.y - eye.y;
					float num4 = vector.z - eye.z;
					if (!(num2 * num2 + num3 * num3 + num4 * num4 > num) && clip.ToViewport(vector.x, vector.y, vector.z, out var viewportX, out var viewportY) && !(viewportX < -0.05f) && !(viewportX > 1.05f) && !(viewportY < -0.05f) && !(viewportY > 1.05f))
					{
						var (x, y) = ScreenMath.ViewportToHud(viewportX, viewportY, halfWidth, halfHeight);
						DrawBar(_canvas, in reference, x, y, EnemyBarBook.Alpha(in reference, now, style.Linger), now);
					}
				}
			}
			_canvas.End();
		}
	}

	private static void DrawBar(HudCanvas canvas, in EnemyBarBook.Bar bar, float x, float y, float alpha, float now)
	{
		if (!(alpha <= 0.003f))
		{
			float num = x - 28f;
			canvas.Skew(x, y, 56f, 3f, 2f, UIKitColors.Faded(UIKitColors.Cockpit, 0.16f * alpha));
			float fraction = bar.Fraction;
			if (fraction > 0f)
			{
				canvas.Skew(num + 56f * fraction / 2f, y, 56f * fraction, 3f, 2f, UIKitColors.Faded((fraction < 0.25f) ? UIKitColors.Amber : UIKitColors.Cockpit, 0.78f * alpha));
			}
			float trail = bar.Trail.Trail;
			if (trail > fraction + 0.002f)
			{
				bool flag = EnemyBarBook.Flashing(in bar, now);
				Color colour = (flag ? UIKitColors.Faded(UIKitColors.Bright, 0.95f * alpha) : UIKitColors.Faded(UIKitColors.Orange, 0.7f * alpha));
				canvas.Skew(num + 56f * (fraction + trail) / 2f, y, 56f * (trail - fraction), 3f + (flag ? 1f : 0f), 2f, colour);
			}
		}
	}
}
