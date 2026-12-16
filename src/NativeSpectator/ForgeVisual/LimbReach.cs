using System;
using System.Numerics;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public static class LimbReach
{
	public static void Bend(Transform upper, Transform lower, Transform end, UnityEngine.Vector3 target, UnityEngine.Vector3 bend)
	{
		if (NativeObjects.Gone(upper) || NativeObjects.Gone(lower) || NativeObjects.Gone(end))
		{
			throw new ArgumentException("a limb bone is destroyed");
		}
		if (!EngineCalls.Prepare(out string why))
		{
			throw new InvalidOperationException("an engine call is missing (" + why + ")");
		}
		Bend(upper.Pointer, lower.Pointer, end.Pointer, BodyConvert.N(target), BodyConvert.N(bend));
	}

	internal static void Bend(IntPtr upper, IntPtr lower, IntPtr end, System.Numerics.Vector3 target, System.Numerics.Vector3 bend)
	{
		System.Numerics.Vector3 vector = BodyConvert.Position(upper);
		System.Numerics.Vector3 vector2 = BodyConvert.Position(lower);
		System.Numerics.Vector3 vector3 = BodyConvert.Position(end);
		System.Numerics.Vector3 end2;
		System.Numerics.Vector3 vector4 = PoseSolver.Elbow(vector, target, System.Numerics.Vector3.Distance(vector, vector2), System.Numerics.Vector3.Distance(vector2, vector3), bend, out end2);
		System.Numerics.Quaternion quaternion = BodyMath.FromTo(vector2 - vector, vector4 - vector);
		EngineCalls.SetRotation(upper, BodyConvert.U(quaternion * BodyConvert.N(EngineCalls.Rotation(upper))));
		vector3 = vector + System.Numerics.Vector3.Transform(vector3 - vector, quaternion);
		EngineCalls.SetRotation(lower, BodyConvert.U(BodyMath.FromTo(vector3 - vector4, end2 - vector4) * BodyConvert.N(EngineCalls.Rotation(lower))));
	}
}
