using System;
using UnityEngine;

namespace ForgeCore;

public static class Vec
{
	public static readonly Vector3 Zero = default(Vector3);

	public static readonly Vector3 Up = new Vector3(0f, 1f, 0f);

	public static readonly Vector3 Down = new Vector3(0f, -1f, 0f);

	public static readonly Vector3 Forward = new Vector3(0f, 0f, 1f);

	public static readonly Quaternion Identity = new Quaternion(0f, 0f, 0f, 1f);

	public static float Dot(Vector3 a, Vector3 b)
	{
		return a.x * b.x + a.y * b.y + a.z * b.z;
	}

	public static bool Finite(Vector3 v)
	{
		if (float.IsFinite(v.x) && float.IsFinite(v.y))
		{
			return float.IsFinite(v.z);
		}
		return false;
	}

	public static bool Finite(Quaternion q)
	{
		if (float.IsFinite(q.x) && float.IsFinite(q.y) && float.IsFinite(q.z))
		{
			return float.IsFinite(q.w);
		}
		return false;
	}

	public static float SqrLength(Vector3 v)
	{
		return v.x * v.x + v.y * v.y + v.z * v.z;
	}

	public static float Length(Vector3 v)
	{
		return (float)Math.Sqrt(SqrLength(v));
	}

	public static Vector3 Of(float x, float y, float z)
	{
		Vector3 result = default(Vector3);
		result.x = x;
		result.y = y;
		result.z = z;
		return result;
	}

	public static Vector3 Point(Matrix4x4 m, float x, float y, float z)
	{
		return Of(m.m00 * x + m.m01 * y + m.m02 * z + m.m03, m.m10 * x + m.m11 * y + m.m12 * z + m.m13, m.m20 * x + m.m21 * y + m.m22 * z + m.m23);
	}

	public static Matrix4x4 Multiply(Matrix4x4 a, Matrix4x4 b)
	{
		Matrix4x4 result = default(Matrix4x4);
		result.m00 = a.m00 * b.m00 + a.m01 * b.m10 + a.m02 * b.m20 + a.m03 * b.m30;
		result.m01 = a.m00 * b.m01 + a.m01 * b.m11 + a.m02 * b.m21 + a.m03 * b.m31;
		result.m02 = a.m00 * b.m02 + a.m01 * b.m12 + a.m02 * b.m22 + a.m03 * b.m32;
		result.m03 = a.m00 * b.m03 + a.m01 * b.m13 + a.m02 * b.m23 + a.m03 * b.m33;
		result.m10 = a.m10 * b.m00 + a.m11 * b.m10 + a.m12 * b.m20 + a.m13 * b.m30;
		result.m11 = a.m10 * b.m01 + a.m11 * b.m11 + a.m12 * b.m21 + a.m13 * b.m31;
		result.m12 = a.m10 * b.m02 + a.m11 * b.m12 + a.m12 * b.m22 + a.m13 * b.m32;
		result.m13 = a.m10 * b.m03 + a.m11 * b.m13 + a.m12 * b.m23 + a.m13 * b.m33;
		result.m20 = a.m20 * b.m00 + a.m21 * b.m10 + a.m22 * b.m20 + a.m23 * b.m30;
		result.m21 = a.m20 * b.m01 + a.m21 * b.m11 + a.m22 * b.m21 + a.m23 * b.m31;
		result.m22 = a.m20 * b.m02 + a.m21 * b.m12 + a.m22 * b.m22 + a.m23 * b.m32;
		result.m23 = a.m20 * b.m03 + a.m21 * b.m13 + a.m22 * b.m23 + a.m23 * b.m33;
		result.m30 = a.m30 * b.m00 + a.m31 * b.m10 + a.m32 * b.m20 + a.m33 * b.m30;
		result.m31 = a.m30 * b.m01 + a.m31 * b.m11 + a.m32 * b.m21 + a.m33 * b.m31;
		result.m32 = a.m30 * b.m02 + a.m31 * b.m12 + a.m32 * b.m22 + a.m33 * b.m32;
		result.m33 = a.m30 * b.m03 + a.m31 * b.m13 + a.m32 * b.m23 + a.m33 * b.m33;
		return result;
	}

	public static bool Same(Matrix4x4 a, Matrix4x4 b)
	{
		if (a.m00 == b.m00 && a.m01 == b.m01 && a.m02 == b.m02 && a.m03 == b.m03 && a.m10 == b.m10 && a.m11 == b.m11 && a.m12 == b.m12 && a.m13 == b.m13 && a.m20 == b.m20 && a.m21 == b.m21 && a.m22 == b.m22 && a.m23 == b.m23 && a.m30 == b.m30 && a.m31 == b.m31 && a.m32 == b.m32)
		{
			return a.m33 == b.m33;
		}
		return false;
	}
}
