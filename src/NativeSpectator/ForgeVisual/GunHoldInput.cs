using System.Numerics;

namespace ForgeVisual;

public sealed record GunHoldInput
{
	public Vector3 NativeRight { get; init; }

	public Quaternion NativeRightRotation { get; init; } = Quaternion.Identity;

	public Vector3 NativeLeft { get; init; }

	public Quaternion NativeLeftRotation { get; init; } = Quaternion.Identity;

	public Vector3? NativeMuzzle { get; init; }

	public Vector3? NativeSight { get; init; }

	public GunGrip ModelRight { get; init; }

	public GunGrip ModelLeft { get; init; }

	public Vector3? ModelMuzzle { get; init; }

	public Vector3? ModelSight { get; init; }

	public float ModelLength { get; init; }

	public GunHandAdjust RightAdjust { get; init; }

	public GunHandAdjust LeftAdjust { get; init; }
}
