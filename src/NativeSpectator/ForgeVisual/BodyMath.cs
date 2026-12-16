using System;
using System.Numerics;

namespace ForgeVisual;

internal static class BodyMath
{
	internal static Quaternion LookRotation(Vector3 forward, Vector3 up)
	{
		if (forward.LengthSquared() < 1E-12f)
		{
			return Quaternion.Identity;
		}
		Vector3 vector = Vector3.Normalize(forward);
		Vector3 value = Vector3.Cross(up, vector);
		if (value.LengthSquared() < 1E-12f)
		{
			value = Vector3.Cross((Math.Abs(vector.Y) < 0.99f) ? Vector3.UnitY : Vector3.UnitX, vector);
		}
		value = Vector3.Normalize(value);
		Vector3 vector2 = Vector3.Cross(vector, value);
		return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new Matrix4x4(value.X, value.Y, value.Z, 0f, vector2.X, vector2.Y, vector2.Z, 0f, vector.X, vector.Y, vector.Z, 0f, 0f, 0f, 0f, 1f)));
	}

	internal static Quaternion FromTo(Vector3 from, Vector3 to)
	{
		if (from.LengthSquared() < 1E-12f || to.LengthSquared() < 1E-12f)
		{
			return Quaternion.Identity;
		}
		Vector3 vector = Vector3.Normalize(from);
		Vector3 vector2 = Vector3.Normalize(to);
		float num = Vector3.Dot(vector, vector2);
		if (num >= 0.999999f)
		{
			return Quaternion.Identity;
		}
		if (num <= -0.999999f)
		{
			Vector3 value = Vector3.Cross(Vector3.UnitX, vector);
			if (value.LengthSquared() < 1E-06f)
			{
				value = Vector3.Cross(Vector3.UnitY, vector);
			}
			return Quaternion.CreateFromAxisAngle(Vector3.Normalize(value), (float)Math.PI);
		}
		return Quaternion.Normalize(new Quaternion(Vector3.Cross(vector, vector2), 1f + num));
	}

	internal static Vector3 Rotate(Quaternion q, Vector3 v)
	{
		return Vector3.Transform(v, q);
	}

	internal static Quaternion SkeletonFrame(Vector3 leftArm, Vector3 rightArm, Vector3 hips)
	{
		Vector3 vector = Vector3.Normalize(rightArm - leftArm);
		Vector3 vector2 = (leftArm + rightArm) * 0.5f - hips;
		Vector3 vector3 = Vector3.Normalize(Vector3.Cross(vector, vector2));
		vector2 = Vector3.Cross(vector3, vector);
		return LookRotation(vector3, vector2);
	}

	internal static Quaternion BoneFrame(Vector3 along)
	{
		if (along.LengthSquared() < 1E-08f)
		{
			return Quaternion.Identity;
		}
		along = Vector3.Normalize(along);
		return LookRotation(along, (Math.Abs(Vector3.Dot(along, Vector3.UnitZ)) > 0.8f) ? Vector3.UnitY : Vector3.UnitZ);
	}
}
