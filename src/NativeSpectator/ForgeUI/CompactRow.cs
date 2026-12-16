using System;
using UnityEngine;

namespace ForgeUI;

internal static class CompactRow
{
	internal const float Width = 300f;

	internal const float Height = 26f;

	internal const float Gap = 6f;

	internal const float ValuePx = 16f;

	internal const float NamePx = 16f;

	internal const float SmallPx = 14f;

	internal const float KeyColumn = 30f;

	internal const float Inset = 6f;

	internal const float KindGap = 10f;

	internal const float Backing = 0.5f;

	internal const float Text = 0.92f;

	internal const float Kind = 0.78f;

	internal static void Plate(HudCanvas canvas, float right, float cy, float w, float h, float flash, Color edge)
	{
		float unit = canvas.Unit;
		canvas.Plate(right - w / 2f, cy, w, h, 0f, Color.Lerp(UIKitColors.Faded(UIKitColors.Plate, 0.5f), UIKitColors.Faded(UIKitColors.Cockpit, 0.3f), flash));
		canvas.Rect(right - w / 2f, cy - h / 2f + 0.5f * unit, w, unit, UIKitColors.Faded(UIKitColors.Cockpit, 0.22f));
		canvas.Rect(right - w + 0.6f * unit, cy, 1.2f * unit, h - 6f * unit, edge);
	}

	internal static float KeyCentre(float right, float keyWidth, float u)
	{
		return right - 6f * u - Math.Max(30f * u, keyWidth) / 2f;
	}

	internal static float NameRight(float right, float keyWidth, float u)
	{
		return right - 6f * u - Math.Max(30f * u, keyWidth) - 8f * u;
	}

	internal static float ValueLeft(float right, float w, float u)
	{
		return right - w + 10f * u;
	}
}
