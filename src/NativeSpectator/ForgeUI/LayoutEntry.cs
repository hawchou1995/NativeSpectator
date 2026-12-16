using System;

namespace ForgeUI;

internal sealed class LayoutEntry
{
	internal int Run;

	public string Id { get; }

	public HudSlot Slot { get; set; }

	public bool Visible { get; set; }

	public bool WeaponListStandIn { get; set; }

	public HudRegion Home { get; internal set; }

	public bool BesideStandIn => Home != Slot.Region;

	public float DrawnWidth { get; set; }

	public float DrawnHeight { get; set; }

	public LayoutState State { get; internal set; }

	public float RootX { get; internal set; }

	public float RootY { get; internal set; }

	public HudBox Box { get; internal set; }

	internal float Width => Math.Max(Slot.Width, DrawnWidth);

	internal float Height => Math.Max(Slot.Height, DrawnHeight);

	public LayoutEntry(string id, HudSlot slot)
	{
		Id = id;
		Slot = slot;
	}
}
