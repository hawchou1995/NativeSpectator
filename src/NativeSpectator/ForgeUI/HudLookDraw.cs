using System;
using UnityEngine;

namespace ForgeUI;

internal static class HudLookDraw
{
	internal const float LowHealth = 0.35f;

	private static readonly LookSprite?[] PackIcons = new LookSprite[5]
	{
		null,
		new LookSprite("icon_medicalpack"),
		new LookSprite("icon_ammunitionpack"),
		new LookSprite("icon_toolrefillpack"),
		new LookSprite("icon_disinfectionpack")
	};

	private static readonly Color MediTint = UIKitColors.Readable(HudLook.MediPack);

	private static readonly Color AmmoTint = UIKitColors.Readable(HudLook.AmmoPack);

	private static readonly Color ToolTint = UIKitColors.Readable(HudLook.ToolPack);

	internal static float Stage(HudCanvas canvas, HudLook look)
	{
		return canvas.Unit * look.Scale;
	}

	internal static (float Left, float Right, float Top, float Bottom) Screen(HudElement hud)
	{
		return (Left: 0f - hud.HalfWidth, Right: hud.HalfWidth, Top: hud.HalfHeight, Bottom: 0f - hud.HalfHeight);
	}

	internal static void Begin(HudCanvas c, HudLook look, UIKitFont? face = null)
	{
		c.WideFaces = true;
		c.CapFace = look.Face;
		c.Shadowed = look.Panel == HudPanelStyle.Bare;
		c.Font = face ?? look.Face;
		c.Outline = look.Outline;
		c.OutlineColour = look.OutlineColour;
		c.Alpha = 1f;
		c.Tracking = 0f;
	}

	internal static void Font(HudCanvas c, HudLook look, UIKitFont font)
	{
		c.Font = font;
		c.Tracking = ((font == look.Name) ? look.NameTracking : 0f);
	}

	internal static void Panel(HudCanvas c, HudLook look, float left, float top, float width, float height, float s, bool system, bool light = false, float bracketInset = -6f)
	{
		if (look.Panel == HudPanelStyle.Plate)
		{
			c.Plate(left + width / 2f, top - height / 2f, width, height, 0f, light ? look.PlateLight : look.Plate);
		}
		if (system && look.Brackets)
		{
			Brackets(c, look.Text, left, top, width, height, s, bracketInset);
		}
	}

	internal static void Brackets(HudCanvas c, Color colour, float left, float top, float width, float height, float s, float inset)
	{
		float num = 12f * s;
		float num2 = 2f * s;
		float num3 = left + inset * s;
		float num4 = top - inset * s;
		float num5 = left + width - inset * s;
		float num6 = top - height + inset * s;
		c.Rect(num3 + num / 2f, num4 - num2 / 2f, num, num2, colour);
		c.Rect(num3 + num2 / 2f, num4 - num / 2f, num2, num, colour);
		c.Rect(num5 - num / 2f, num6 + num2 / 2f, num, num2, colour);
		c.Rect(num5 - num2 / 2f, num6 + num / 2f, num2, num, colour);
	}

	internal static void Bar(HudCanvas c, HudLook look, float left, float y, float width, float height, float value, Color colour, bool fromRight, int cells, float s, Color? track = null)
	{
		value = Ease.Clamp01(value);
		HudBarStyle bar = look.Bar;
		if (bar != 0)
		{
			if (bar != HudBarStyle.Hairline)
			{
				float num = width * value;
				float num2 = (fromRight ? left : (left + num));
				float num3 = (fromRight ? (left + width - num) : (left + width));
				c.Tiled(UIKitSprites.Hatch, (num2 + num3) / 2f, y, num3 - num2, height, 4f * s, Faded(look.Text, 0.45f));
				if (value > 0f)
				{
					c.Rect(fromRight ? (left + width - num / 2f) : (left + num / 2f), y, num, height, colour);
				}
				return;
			}
		}
		else
		{
			float num4 = 2f * s;
			int num5 = Math.Max(1, cells);
			float num6 = (width - num4 * (float)(num5 - 1)) / (float)num5;
			if (!(num6 <= 0f))
			{
				float num7 = height * 0.36f;
				int num8 = ((value > 0f) ? Math.Max(1, (int)MathF.Round(value * (float)num5)) : 0);
				for (int i = 0; i < num5; i++)
				{
					float x = left + (float)i * (num6 + num4) + num6 / 2f;
					bool flag = (fromRight ? (i >= num5 - num8) : (i < num8));
					c.Skew(x, y, num6, height, 0f - num7, flag ? colour : (track ?? Faded(colour, 0.2f)));
				}
				return;
			}
		}
		c.Rect(left + width / 2f, y, width, Math.Max(c.Unit, s), look.Line);
		if (value > 0f)
		{
			c.Rect(fromRight ? (left + width - width * value / 2f) : (left + width * value / 2f), y, width * value, height, colour);
		}
	}

	internal static float Key(HudCanvas c, HudLook look, string key, float x, float y, float size, float s, bool selected, bool measureOnly = false)
	{
		float px = look.Meta * look.Scale;
		float num = Math.Max(size, c.TextWidth(key, px, bold: true) + 8f * s);
		if (measureOnly)
		{
			return num;
		}
		float outline = c.Outline;
		c.Outline = 0f;
		switch (look.Keys)
		{
		case HudKeyStyle.Outline:
			if (selected)
			{
				c.Plate(x, y, num, size, 0f, look.Accent);
			}
			else
			{
				Box(c, x, y, num, size, s, Faded(look.Text, 0.35f));
			}
			c.Text(key, x, y, px, selected ? look.Ink : look.Dim, HudAlign.Centre, bold: true);
			break;
		case HudKeyStyle.Dark:
			c.Plate(x, y, num, size, 2f * s, selected ? look.Text : new Color(0f, 0f, 0f, 0.72f));
			c.Text(key, x, y, px, selected ? look.Ink : look.Text, HudAlign.Centre);
			break;
		default:
			Box(c, x, y, num, size, s * 1.5f, look.Text);
			c.Text(key, x, y, px, look.Text, HudAlign.Centre);
			break;
		}
		c.Outline = outline;
		return num;
	}

	internal static float LightKey(HudCanvas c, HudLook look, string key, float x, float y, float size, float s, float px)
	{
		if (look.Keys != 0)
		{
			return Key(c, look, key, x, y, size, s, selected: false);
		}
		float num = Math.Max(size, c.TextWidth(key, px, bold: true) + 8f * s);
		c.Plate(x, y, num, size, 0f, look.Text);
		float outline = c.Outline;
		c.Outline = 0f;
		c.Text(key, x, y, px, look.Ink, HudAlign.Centre, bold: true);
		c.Outline = outline;
		return num;
	}

	internal static void Box(HudCanvas c, float x, float y, float width, float height, float t, Color colour)
	{
		c.Rect(x, y + height / 2f - t / 2f, width, t, colour);
		c.Rect(x, y - height / 2f + t / 2f, width, t, colour);
		c.Rect(x - width / 2f + t / 2f, y, t, height - 2f * t, colour);
		c.Rect(x + width / 2f - t / 2f, y, t, height - 2f * t, colour);
	}

	internal static void PackIcon(HudCanvas c, HudLook look, float x, float y, float size, ResourcePackKind kind)
	{
		Sprite sprite = PackIcons[(uint)kind]?.Get(look);
		if ((object)sprite != null)
		{
			c.Icon(sprite, x, y, size, size, kind switch
			{
				ResourcePackKind.Medi => MediTint,
				ResourcePackKind.Ammo => AmmoTint,
				ResourcePackKind.Tool => ToolTint,
				_ => UIKitColors.Readable(look.Infection),
			});
		}
	}

	internal static void Cell(HudCanvas c, HudLook look, float left, float y, float width, float height, Sprite? icon, float share, bool infinite, float s)
	{
		float x = left + width / 2f;
		if (look.CellBacking.a > 0f)
		{
			c.Plate(x, y, width, height, 0f, look.CellBacking);
		}
		Box(c, x, y, width, height, c.Unit, look.CellLine);
		bool flag = !infinite && share >= 0f && share <= 0.001f;
		if (icon != null)
		{
			Sprite sprite = IconSilhouette.Of(icon);
			if ((object)sprite != null)
			{
				c.Icon(sprite, x, y, width - 6f * s, height - 6f * s, Faded(look.Text, flag ? 0.45f : 0.95f));
			}
		}
		if (infinite || !(share < 0f))
		{
			float num = (infinite ? 1f : Ease.Clamp01(share));
			Color colour = (infinite ? look.Ok : look.AmmoColour(num));
			float y2 = y - height / 2f - 4f * s;
			float num2 = (infinite ? (width - 10f * s) : width);
			c.Rect(left + num2 / 2f, y2, num2, 4f * s, Faded(colour, 0.25f));
			if (num > 0f)
			{
				c.Rect(left + num2 * num / 2f, y2, num2 * num, 4f * s, colour);
			}
			if (infinite)
			{
				c.Text("∞", left + width - 4f * s, y2, look.Meta * look.Scale, colour, HudAlign.Centre, bold: true);
			}
		}
	}

	internal static Color Faded(Color colour, float alpha)
	{
		return new Color(colour.r, colour.g, colour.b, colour.a * alpha);
	}
}
