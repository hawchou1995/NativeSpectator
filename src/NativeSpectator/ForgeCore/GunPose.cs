using System;
using UnityEngine;

namespace ForgeCore;

public static class GunPose
{
	public static readonly Vector3 RaisedMuzzleOffset = new Vector3(0.08f, -0.08f, 0.6f);

	public static Vector3 RaisedMuzzle(Vector3 position, Vector3 right, Vector3 up, Vector3 forward)
	{
		return position + right * RaisedMuzzleOffset.x + up * RaisedMuzzleOffset.y + forward * RaisedMuzzleOffset.z;
	}

	public static Vector3 ToYawFrame(Vector3 offset, Vector3 facing)
	{
		Axes(facing, out var right, out var forward);
		return new Vector3(offset.x * right.x + offset.z * right.z, offset.y, offset.x * forward.x + offset.z * forward.z);
	}

	public static Vector3 FromYawFrame(Vector3 local, Vector3 facing)
	{
		Axes(facing, out var right, out var forward);
		return right * local.x + new Vector3(0f, local.y, 0f) + forward * local.z;
	}

	private static void Axes(Vector3 facing, out Vector3 right, out Vector3 forward)
	{
		Vector3 vector = new Vector3(facing.x, 0f, facing.z);
		float num = MathF.Sqrt(vector.x * vector.x + vector.z * vector.z);
		forward = ((num < 0.001f) ? new Vector3(0f, 0f, 1f) : new Vector3(vector.x / num, 0f, vector.z / num));
		right = new Vector3(forward.z, 0f, 0f - forward.x);
	}
}
