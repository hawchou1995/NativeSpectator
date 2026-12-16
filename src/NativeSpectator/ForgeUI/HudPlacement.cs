using System;

namespace ForgeUI;

public readonly struct HudPlacement
{
	public HudAnchor Anchor { get; }

	public float X { get; }

	public float Y { get; }

	public float Width { get; }

	public float Height { get; }

	public float AnchorX => (float)((int)Anchor % 3) / 2f;

	public float AnchorY => (float)((int)Anchor / 3) / 2f;

	public static float Unit(float halfHeight)
	{
		return halfHeight / 540f;
	}

	public HudPlacement(HudAnchor anchor, float x, float y, float width, float height)
	{
		Anchor = anchor;
		X = x;
		Y = y;
		Width = Math.Max(0f, width);
		Height = Math.Max(0f, height);
	}

	public HudBox Box(float halfWidth, float halfHeight)
	{
		float num = Unit(halfHeight);
		float num2 = (2f * AnchorX - 1f) * halfWidth + (X - AnchorX * Width) * num;
		float num3 = (1f - 2f * AnchorY) * halfHeight - (Y - AnchorY * Height) * num;
		return new HudBox(num2, num3 - Height * num, num2 + Width * num, num3);
	}
}
