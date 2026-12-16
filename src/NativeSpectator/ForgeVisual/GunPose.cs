using System;
using System.Numerics;

namespace ForgeVisual;

internal static class GunPose
{
	internal static GunFrame Follow(in GunFrame restParent, in GunFrame currentParent, in GunFrame restChild)
	{
		Validate(in restParent);
		Validate(in currentParent);
		Validate(in restChild);
		Quaternion quaternion = Quaternion.Inverse(restParent.Rotation);
		Vector3 value = Vector3.Transform(restChild.Position - restParent.Position, quaternion);
		Quaternion rotation = Quaternion.Normalize(currentParent.Rotation * quaternion * restChild.Rotation);
		return new GunFrame(currentParent.Position + Vector3.Transform(value, currentParent.Rotation), rotation);
	}

	internal static GunFrame FollowHand(in GunFrame restGrip, in GunFrame currentGrip, in GunFrame restHand, in GunFrame currentHand, in GunFrame target)
	{
		Validate(in currentHand);
		GunFrame gunFrame = Follow(in restGrip, in currentGrip, in restHand);
		GunFrame gunFrame2 = Follow(in restGrip, in currentGrip, in target);
		Quaternion rotation = Quaternion.Normalize(currentHand.Rotation * Quaternion.Inverse(gunFrame.Rotation) * gunFrame2.Rotation);
		return new GunFrame(gunFrame2.Position + currentHand.Position - gunFrame.Position, rotation);
	}

	private static void Validate(in GunFrame frame)
	{
		Vector3 position = frame.Position;
		if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z) || !float.IsFinite(frame.Rotation.LengthSquared()) || MathF.Abs(frame.Rotation.LengthSquared() - 1f) > 0.001f)
		{
			throw new ArgumentException("A gun socket's pose must be finite with a unit rotation.");
		}
	}
}
