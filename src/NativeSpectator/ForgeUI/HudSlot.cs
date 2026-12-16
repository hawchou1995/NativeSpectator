using System;

namespace ForgeUI;

public readonly struct HudSlot
{
	public HudRegion Region { get; }

	public int Priority { get; }

	public float Width { get; }

	public float Height { get; }

	public int Row { get; }

	public float Space { get; }

	public HudSlot(HudRegion region, int priority = 0, float width = 0f, float height = 0f, int row = 0, float space = 0f)
	{
		Region = region;
		Priority = priority;
		Width = Math.Max(0f, width);
		Height = Math.Max(0f, height);
		Row = row;
		Space = Math.Max(0f, space);
	}

	public HudSlot With(int priority, float width, float height)
	{
		return new HudSlot(Region, priority, width, height, Row, Space);
	}
}
