using System.Numerics;

namespace ForgeVisual;

public sealed record GunGripEntry(string Preset, Vector3? Muzzle, Vector3? Sight, GunHandAdjust Right, GunHandAdjust Left)
{
	public Vector3? ShellEject { get; init; }

	public Vector3? Flashlight { get; init; }
}
