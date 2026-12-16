using UnityEngine;

namespace ForgeVisual;

public sealed class DressOptions
{
	public static readonly DressOptions Default = new DressOptions();

	public bool HideNative { get; set; } = true;

	public bool FitLength { get; set; }

	public float MaxScale { get; set; } = 2f;

	public bool Layer { get; set; } = true;

	public Quaternion Rotation { get; set; } = Quaternion.identity;

	public string? Name { get; set; }
}
