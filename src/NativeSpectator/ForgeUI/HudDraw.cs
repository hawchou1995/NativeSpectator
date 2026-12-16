using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ForgeUI;

public static class HudDraw
{
	private static readonly Dictionary<IntPtr, string> Shown = new Dictionary<IntPtr, string>();

	private static readonly Dictionary<IntPtr, (string Value, float Size, float Width)> Measured = new Dictionary<IntPtr, (string, float, float)>();

	internal static void Forget()
	{
		Shown.Clear();
		Measured.Clear();
	}

	public static void SetActive(Component component, bool active)
	{
		if (component.gameObject.activeSelf != active)
		{
			component.gameObject.SetActive(active);
		}
	}

	public static void SetText(TextMeshPro text, string value)
	{
		IntPtr pointer = text.Pointer;
		if (!Shown.TryGetValue(pointer, out string value2) || ((object)value2 != value && !string.Equals(value2, value, StringComparison.Ordinal)))
		{
			text.SetText(value);
			Shown[pointer] = value;
		}
	}

	public static void Box(SpriteRenderer sprite, float right, float centre, float width, float height, Color colour, float aspect = 1f)
	{
		SetActive(sprite, active: true);
		Transform transform = sprite.transform;
		Vector3 vector = new Vector3(right - width / 2f, centre, 0f);
		if (transform.localPosition != vector)
		{
			transform.localPosition = vector;
		}
		Vector3 vector2 = new Vector3(width, height * aspect, 1f);
		if (transform.localScale != vector2)
		{
			transform.localScale = vector2;
		}
		if (sprite.color != colour)
		{
			sprite.color = colour;
		}
	}

	public static void Frame(SpriteRenderer[] lines, float right, float centre, float width, float height, Color colour)
	{
		Box(lines[0], right, centre + height / 2f - 0.5f, width, 1f, colour);
		Box(lines[1], right, centre - height / 2f + 0.5f, width, 1f, colour);
		Box(lines[2], right - width + 1f, centre, 1f, height, colour);
		Box(lines[3], right, centre, 1f, height, colour);
	}

	public static float Line(HudElement hud, TextMeshPro text, string value, float px, float x, float centre, Color colour, bool centred, float maxWidth = 0f)
	{
		SetActive(text, active: true);
		SetText(text, value);
		float num = hud.Px(px);
		if (Math.Abs(text.fontSize - num) > 0.001f)
		{
			text.fontSize = num;
		}
		float num2 = Measure(text, value, num);
		if (maxWidth > 0f && num2 > maxWidth)
		{
			num *= maxWidth / num2;
			num2 = maxWidth;
			text.fontSize = num;
		}
		if (text.alignment != TextAlignmentOptions.MidlineLeft)
		{
			text.alignment = TextAlignmentOptions.MidlineLeft;
		}
		if (text.rectTransform.pivot.x != 0f)
		{
			text.rectTransform.pivot = new Vector2(0f, 0.5f);
		}
		Vector3 vector = new Vector3(centred ? (x - num2 / 2f) : (x - num2), centre, 0f);
		if (text.transform.localPosition != vector)
		{
			text.transform.localPosition = vector;
		}
		if (text.color != colour)
		{
			text.color = colour;
		}
		return num2;
	}

	public static float Measure(TextMeshPro text, string value, float size)
	{
		IntPtr pointer = text.Pointer;
		if (Measured.TryGetValue(pointer, out (string, float, float) value2) && value2.Item1 == value && value2.Item2 == size)
		{
			return value2.Item3;
		}
		float num;
		if (text.text == value && Math.Abs(text.fontSize - size) <= 0.001f)
		{
			text.ForceMeshUpdate(ignoreActiveState: true);
			num = Math.Max(text.preferredWidth, text.textBounds.size.x) * text.transform.localScale.x;
		}
		else
		{
			num = text.GetPreferredValues(value, float.PositiveInfinity, float.PositiveInfinity).x * text.transform.localScale.x * (size / Math.Max(text.fontSize, 0.01f));
		}
		Measured[pointer] = (value, size, num);
		return num;
	}
}
