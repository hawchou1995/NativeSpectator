using System;
using System.Collections.Generic;
using System.Numerics;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;

namespace ForgeVisual;

internal static class BodyConvert
{
	internal static System.Numerics.Vector3 N(UnityEngine.Vector3 v)
	{
		return new System.Numerics.Vector3(v.x, v.y, v.z);
	}

	internal static System.Numerics.Quaternion N(UnityEngine.Quaternion q)
	{
		return new System.Numerics.Quaternion(q.x, q.y, q.z, q.w);
	}

	internal static UnityEngine.Quaternion U(System.Numerics.Quaternion q)
	{
		UnityEngine.Quaternion result = default(UnityEngine.Quaternion);
		result.x = q.X;
		result.y = q.Y;
		result.z = q.Z;
		result.w = q.W;
		return result;
	}

	internal static UnityEngine.Vector3 U(System.Numerics.Vector3 v)
	{
		UnityEngine.Vector3 result = default(UnityEngine.Vector3);
		result.x = v.X;
		result.y = v.Y;
		result.z = v.Z;
		return result;
	}

	internal static System.Numerics.Vector3 Position(IntPtr transform)
	{
		return N(EngineCalls.Position(transform));
	}

	internal static Dictionary<IntPtr, UnityEngine.Matrix4x4> BindRest(Component root, Transform frame)
	{
		Dictionary<IntPtr, UnityEngine.Matrix4x4> dictionary = new Dictionary<IntPtr, UnityEngine.Matrix4x4>();
		UnityEngine.Matrix4x4 worldToLocalMatrix = frame.worldToLocalMatrix;
		foreach (SkinnedMeshRenderer componentsInChild in root.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true))
		{
			Mesh mesh = ((componentsInChild == null) ? null : componentsInChild.sharedMesh);
			if (mesh == null)
			{
				continue;
			}
			Il2CppReferenceArray<Transform> bones = componentsInChild.bones;
			Il2CppStructArray<UnityEngine.Matrix4x4> bindposes = mesh.bindposes;
			if (bones == null || bindposes == null || bindposes.Length != bones.Length)
			{
				continue;
			}
			UnityEngine.Matrix4x4 matrix4x = worldToLocalMatrix * componentsInChild.transform.localToWorldMatrix;
			for (int i = 0; i < bones.Length; i++)
			{
				if (bones[i] != null && !dictionary.ContainsKey(bones[i].Pointer))
				{
					dictionary[bones[i].Pointer] = matrix4x * bindposes[i].inverse;
				}
			}
		}
		return dictionary;
	}

	internal static bool IsLocal(PlayerAgent agent)
	{
		if (agent.IsLocallyOwned && agent.Owner != null && Session.LocalLookup != 0L)
		{
			return agent.Owner.Lookup == Session.LocalLookup;
		}
		return false;
	}
}
