using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public static class SkinRebind
{
	public static string? Rebind(Transform part, Transform source, IReadOnlyDictionary<IntPtr, Matrix4x4> targetRest, IReadOnlyDictionary<IntPtr, Transform> bones, float tolerance, Func<int, Mesh, Matrix4x4[], Mesh> meshFor, out SkinRebindResult result)
	{
		result = default(SkinRebindResult);
		List<(SkinnedMeshRenderer, Transform[], Matrix4x4[], Transform)> list = new List<(SkinnedMeshRenderer, Transform[], Matrix4x4[], Transform)>();
		float num = 0f;
		float num2 = 0f;
		int num3 = 0;
		foreach (SkinnedMeshRenderer componentsInChild in part.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true))
		{
			Mesh mesh = ((componentsInChild == null) ? null : componentsInChild.sharedMesh);
			if (mesh == null)
			{
				return "deform-mesh-missing";
			}
			Il2CppReferenceArray<Transform> bones2 = componentsInChild.bones;
			Il2CppStructArray<Matrix4x4> bindposes = mesh.bindposes;
			if (bones2 == null || bindposes == null || bindposes.Length != bones2.Length)
			{
				return "deform-bindpose-mismatch:" + componentsInChild.name;
			}
			Matrix4x4 matrix4x = source.worldToLocalMatrix * componentsInChild.transform.localToWorldMatrix;
			Matrix4x4 matrix4x2 = part.worldToLocalMatrix * componentsInChild.transform.localToWorldMatrix;
			Transform[] array = new Transform[bones2.Length];
			Matrix4x4[] array2 = new Matrix4x4[bones2.Length];
			for (int i = 0; i < bones2.Length; i++)
			{
				Transform transform = bones2[i];
				if (transform == null)
				{
					array2[i] = bindposes[i];
					continue;
				}
				if (!bones.TryGetValue(transform.Pointer, out Transform value))
				{
					return "deform-bone-unmapped:" + transform.name;
				}
				if (!targetRest.TryGetValue(value.Pointer, out var value2))
				{
					return "deform-target-bind-missing:" + value.name;
				}
				Matrix4x4 matrix4x3 = matrix4x * bindposes[i].inverse;
				num = Math.Max(num, (Column(matrix4x3) - Column(value2)).magnitude);
				num2 = Math.Max(num2, Basis(matrix4x3, value2));
				if (num > tolerance || num2 > tolerance)
				{
					return "deform-pose-mismatch:" + transform.name;
				}
				array[i] = value;
				array2[i] = value2.inverse * matrix4x2;
				num3++;
			}
			Transform value3;
			Transform item = ((componentsInChild.rootBone != null && bones.TryGetValue(componentsInChild.rootBone.Pointer, out value3)) ? value3 : null);
			list.Add((componentsInChild, array, array2, item));
		}
		if (list.Count == 0)
		{
			return "deform-no-renderer";
		}
		for (int j = 0; j < list.Count; j++)
		{
			(SkinnedMeshRenderer, Transform[], Matrix4x4[], Transform) tuple = list[j];
			SkinnedMeshRenderer item2 = tuple.Item1;
			Transform[] item3 = tuple.Item2;
			Matrix4x4[] item4 = tuple.Item3;
			Transform item5 = tuple.Item4;
			item2.sharedMesh = meshFor(j, item2.sharedMesh, item4);
			item2.bones = new Il2CppReferenceArray<Transform>(item3);
			if (item5 != null)
			{
				item2.rootBone = item5;
			}
		}
		result = new SkinRebindResult(list.Count, num3, num, num2);
		return null;
	}

	public static Dictionary<IntPtr, Matrix4x4> BindRest(Transform root)
	{
		return BodyConvert.BindRest(root, root);
	}

	public static Mesh WithBindposes(Mesh mesh, Matrix4x4[] binds)
	{
		Mesh mesh2 = UnityEngine.Object.Instantiate(mesh);
		mesh2.name = mesh.name + " (Forge skin)";
		mesh2.bindposes = new Il2CppStructArray<Matrix4x4>(binds);
		return mesh2;
	}

	private static Vector3 Column(Matrix4x4 matrix)
	{
		return new Vector3(matrix.m03, matrix.m13, matrix.m23);
	}

	private static float Basis(Matrix4x4 a, Matrix4x4 b)
	{
		float num = 0f;
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				num = Math.Max(num, Math.Abs(a[i, j] - b[i, j]));
			}
		}
		return num;
	}
}
