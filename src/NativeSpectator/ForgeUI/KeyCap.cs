using System;
using UnityEngine;

namespace ForgeUI;

internal static class KeyCap
{
	internal const float Px = 15f;

	internal const float Height = 22f;

	internal const float Pad = 7f;

	internal static float Width(HudCanvas canvas, string key)
	{
		return Math.Max(22f * canvas.Unit, canvas.TextWidth(key, 15f) + 14f * canvas.Unit);
	}

	internal static void Draw(HudCanvas canvas, float cx, float cy, float width, float height, string key, Color line, Color text, float fill, Color fillColour)
	{
		float unit = canvas.Unit;
		float num = cx - width / 2f;
		if (fill > 0f)
		{
			canvas.Rect(num + (width - 2f * unit) * fill / 2f + unit, cy, (width - 2f * unit) * fill, height - 2f * unit, fillColour);
		}
		canvas.Rect(cx, cy + height / 2f - 0.5f * unit, width, unit, line);
		canvas.Rect(cx, cy - height / 2f + 0.5f * unit, width, unit, line);
		canvas.Rect(num + 0.5f * unit, cy, unit, height, line);
		canvas.Rect(num + width - 0.5f * unit, cy, unit, height, line);
		if (key.Length > 0)
		{
			canvas.Text(key, cx, cy, 15f, text, HudAlign.Centre);
		}
	}
}
