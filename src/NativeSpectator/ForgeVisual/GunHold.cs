using System;
using System.Numerics;

namespace ForgeVisual;

public static class GunHold
{
	public static GunHoldResult Solve(GunHoldInput input, GunHoldRules rules)
	{
		Finite(input.NativeRight);
		Finite(input.NativeLeft);
		Finite(input.ModelRight.Position);
		Finite(input.ModelLeft.Position);
		Vector3? nativeMuzzle = input.NativeMuzzle;
		if (nativeMuzzle.HasValue)
		{
			Vector3 valueOrDefault = nativeMuzzle.GetValueOrDefault();
			Finite(valueOrDefault);
		}
		nativeMuzzle = input.NativeSight;
		if (nativeMuzzle.HasValue)
		{
			Vector3 valueOrDefault2 = nativeMuzzle.GetValueOrDefault();
			Finite(valueOrDefault2);
		}
		nativeMuzzle = input.ModelMuzzle;
		if (nativeMuzzle.HasValue)
		{
			Vector3 valueOrDefault3 = nativeMuzzle.GetValueOrDefault();
			Finite(valueOrDefault3);
		}
		nativeMuzzle = input.ModelSight;
		if (nativeMuzzle.HasValue)
		{
			Vector3 valueOrDefault4 = nativeMuzzle.GetValueOrDefault();
			Finite(valueOrDefault4);
		}
		if (!(input.ModelLength > 0f) || !float.IsFinite(input.ModelLength))
		{
			throw new ArgumentException("A gun model's length must be positive.");
		}
		float modelLength = input.ModelLength;
		float shownScale = rules.ShownScale;
		Finite(input.RightAdjust.Offset);
		Finite(input.LeftAdjust.Offset);
		Quaternion quaternion = Turn(Unit(input.ModelRight.Rotation ?? input.NativeRightRotation), input.RightAdjust.Angle);
		Quaternion quaternion2 = Turn(Unit(input.ModelLeft.Rotation ?? input.NativeLeftRotation), input.LeftAdjust.Angle);
		Vector3 vector = WristFromTouch(((!input.ModelRight.Rotation.HasValue) ? rules.RightPalm : Vector3.Zero) + input.RightAdjust.Offset, quaternion);
		Vector3 vector2 = WristFromTouch(((!input.ModelLeft.Rotation.HasValue) ? rules.LeftPalm : Vector3.Zero) + input.LeftAdjust.Offset, quaternion2);
		Vector3 vector3 = input.ModelRight.Position * shownScale;
		float z = input.NativeRight.Z - vector3.Z;
		nativeMuzzle = input.NativeMuzzle;
		float num;
		if (nativeMuzzle.HasValue)
		{
			Vector3 valueOrDefault5 = nativeMuzzle.GetValueOrDefault();
			nativeMuzzle = input.ModelMuzzle;
			if (nativeMuzzle.HasValue)
			{
				Vector3 valueOrDefault6 = nativeMuzzle.GetValueOrDefault();
				num = valueOrDefault5.X - shownScale * valueOrDefault6.X;
				goto IL_02b9;
			}
		}
		num = input.NativeRight.X - vector.X - vector3.X;
		goto IL_02b9;
		IL_02b9:
		float x = num;
		nativeMuzzle = input.NativeSight;
		float y;
		if (nativeMuzzle.HasValue)
		{
			Vector3 valueOrDefault7 = nativeMuzzle.GetValueOrDefault();
			nativeMuzzle = input.ModelSight;
			if (nativeMuzzle.HasValue)
			{
				Vector3 valueOrDefault8 = nativeMuzzle.GetValueOrDefault();
				y = valueOrDefault7.Y - shownScale * valueOrDefault8.Y;
				goto IL_036c;
			}
		}
		nativeMuzzle = input.NativeMuzzle;
		if (nativeMuzzle.HasValue)
		{
			Vector3 valueOrDefault9 = nativeMuzzle.GetValueOrDefault();
			nativeMuzzle = input.ModelMuzzle;
			if (nativeMuzzle.HasValue)
			{
				Vector3 valueOrDefault10 = nativeMuzzle.GetValueOrDefault();
				y = valueOrDefault9.Y - shownScale * valueOrDefault10.Y;
				goto IL_036c;
			}
		}
		y = input.NativeRight.Y - vector.Y - vector3.Y;
		goto IL_036c;
		IL_036c:
		Vector3 vector4 = new Vector3(x, y, z);
		GunFrame right = new GunFrame(vector4 + vector3 + vector, quaternion);
		GunFrame left = new GunFrame(vector4 + input.ModelLeft.Position * shownScale + vector2, quaternion2);
		return new GunHoldResult(shownScale, vector4, right, left, shownScale * modelLength);
	}

	public static GunGrip LeftGrip(GunGrip right, Vector3 nativeRight, Quaternion nativeRightRotation, Vector3 nativeLeft, Quaternion nativeLeftRotation, GunHoldRules rules)
	{
		Finite(right.Position);
		Finite(nativeRight);
		Finite(nativeLeft);
		float shownScale = rules.ShownScale;
		Quaternion? rotation = right.Rotation;
		if (rotation.HasValue)
		{
			Quaternion valueOrDefault = rotation.GetValueOrDefault();
			Unit(valueOrDefault);
			Unit(nativeRightRotation);
			Unit(nativeLeftRotation);
			return new GunGrip(right.Position + (nativeLeft - nativeRight) / shownScale, nativeLeftRotation);
		}
		Unit(nativeRightRotation);
		Unit(nativeLeftRotation);
		Vector3 vector = nativeRight + Vector3.Transform(rules.RightPalm, nativeRightRotation);
		Vector3 vector2 = nativeLeft + Vector3.Transform(rules.LeftPalm, nativeLeftRotation);
		return new GunGrip(right.Position + (vector2 - vector) / shownScale);
	}

	public static Vector3 WristFromTouch(Vector3 touch, Quaternion hand)
	{
		return -Vector3.Transform(touch, hand);
	}

	public static GunReach Reach(float shoulderToTarget, GunHoldRules rules)
	{
		if (!(shoulderToTarget > rules.MaxReach))
		{
			if (!(shoulderToTarget > rules.NearReach))
			{
				return GunReach.Ok;
			}
			return GunReach.Near;
		}
		return GunReach.Out;
	}

	public static Vector3 IntoReach(Vector3 shoulder, Vector3 target, Vector3 along, GunHoldRules rules)
	{
		Finite(shoulder);
		Finite(target);
		Finite(along);
		Vector3 vector = target - shoulder;
		float num = vector.LengthSquared() - rules.MaxReach * rules.MaxReach;
		if (num <= 0f)
		{
			return target;
		}
		float num2 = Vector3.Dot(vector, along);
		float num3 = num2 * num2 - num;
		if (num3 <= 0f)
		{
			return target;
		}
		float num4 = num2 - MathF.Sqrt(num3);
		if (!(num4 > 0f))
		{
			return target;
		}
		return target - along * num4;
	}

	public static bool LengthInRange(float shownLength, GunHoldRules rules)
	{
		if (shownLength >= rules.LengthMin)
		{
			return shownLength <= rules.LengthMax;
		}
		return false;
	}

	public static int HipItemFov(int gameFov, GunHoldRules rules)
	{
		return (int)MathF.Round((float)gameFov + (float)(rules.HipItemFov - gameFov) * rules.HipItemFovWeight, MidpointRounding.AwayFromZero);
	}

	public static int SightLookFov(float magnification, GunHoldRules rules)
	{
		if (!(magnification >= 1f) || !float.IsFinite(magnification))
		{
			throw new ArgumentException("A sight's magnification must be 1 or more.");
		}
		return (int)MathF.Round(MathF.Atan(MathF.Tan((float)rules.OpenSightLookFov * (float)Math.PI / 360f) / magnification) * 360f / (float)Math.PI, MidpointRounding.AwayFromZero);
	}

	private static Quaternion Turn(Quaternion q, float degrees)
	{
		if (!float.IsFinite(degrees))
		{
			throw new ArgumentException("A hand's turn must be a finite angle.");
		}
		if (degrees != 0f)
		{
			return Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, degrees * (float)Math.PI / 180f) * q);
		}
		return q;
	}

	private static Quaternion Unit(Quaternion q)
	{
		float num = q.Length();
		if (!float.IsFinite(num) || num < 1E-06f)
		{
			throw new ArgumentException("A grip rotation must be a finite, non-zero quaternion.");
		}
		return Quaternion.Normalize(q);
	}

	private static void Finite(Vector3 v)
	{
		if (!float.IsFinite(v.X) || !float.IsFinite(v.Y) || !float.IsFinite(v.Z))
		{
			throw new ArgumentException("A gun point must be a finite number.");
		}
	}
}
