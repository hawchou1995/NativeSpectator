using System;
using UnityEngine;

namespace ForgeVisual;

public sealed class GunMountOptions
{
	public Quaternion Front { get; set; } = Quaternion.identity;

	public string Name { get; set; } = "ForgeVisual.GunModel";

	public Func<Transform, GunSockets> Sockets { get; set; } = GunSockets.Find;

	public GunGrips? Grips { get; set; }

	public GunSights? Sights { get; set; }

	public bool Adopt { get; set; }

	public Bounds? DrawnBounds { get; set; }

	public bool MagazineVisible { get; set; } = true;

	public Action<Transform, Transform?, int>? ApplyView { get; set; }

	public Action<ItemEquippable>? Bound { get; set; }

	public Action<string>? Viewed { get; set; }

	public Action<IntPtr>? Released { get; set; }
}
