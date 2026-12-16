using System.Numerics;

namespace ForgeVisual;

public sealed record GunHoldPreset(string Id, uint Gear, string LeftAnim, string RightAnim, GunFrame Right, GunFrame Left, Vector3 Muzzle, Vector3? Sight)
{
	public GunHoldInput On(GunHoldInput model)
	{
		return model with
		{
			NativeRight = Right.Position,
			NativeRightRotation = Right.Rotation,
			NativeLeft = Left.Position,
			NativeLeftRotation = Left.Rotation,
			NativeMuzzle = Muzzle,
			NativeSight = Sight
		};
	}
}
