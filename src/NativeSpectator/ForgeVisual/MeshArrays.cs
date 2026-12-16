using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public static class MeshArrays
{
	public static Mesh Build(string name, float[] positions, float[]? normals, float[]? uv, float[]? tangents, int[] indices, IReadOnlyList<(int Start, int Count)>? submeshes = null)
	{
		int num = positions.Length / 3;
		Mesh mesh = new Mesh
		{
			name = name,
			indexFormat = ((num > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16)
		};
		Vector3[] array = new Vector3[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = new Vector3
			{
				x = positions[i * 3],
				y = positions[i * 3 + 1],
				z = positions[i * 3 + 2]
			};
		}
		mesh.vertices = new Il2CppStructArray<Vector3>(array);
		if (normals != null)
		{
			Vector3[] array2 = new Vector3[num];
			for (int j = 0; j < num; j++)
			{
				array2[j] = new Vector3
				{
					x = normals[j * 3],
					y = normals[j * 3 + 1],
					z = normals[j * 3 + 2]
				};
			}
			mesh.normals = new Il2CppStructArray<Vector3>(array2);
		}
		if (uv != null)
		{
			Vector2[] array3 = new Vector2[num];
			for (int k = 0; k < num; k++)
			{
				array3[k] = new Vector2
				{
					x = uv[k * 2],
					y = uv[k * 2 + 1]
				};
			}
			mesh.uv = new Il2CppStructArray<Vector2>(array3);
		}
		if (tangents != null)
		{
			Vector4[] array4 = new Vector4[num];
			for (int l = 0; l < num; l++)
			{
				array4[l] = new Vector4
				{
					x = tangents[l * 4],
					y = tangents[l * 4 + 1],
					z = tangents[l * 4 + 2],
					w = tangents[l * 4 + 3]
				};
			}
			mesh.tangents = new Il2CppStructArray<Vector4>(array4);
		}
		if (submeshes == null)
		{
			mesh.triangles = new Il2CppStructArray<int>(indices);
		}
		else
		{
			mesh.subMeshCount = submeshes.Count;
			for (int m = 0; m < submeshes.Count; m++)
			{
				int[] array5 = new int[submeshes[m].Count];
				Array.Copy(indices, submeshes[m].Start, array5, 0, array5.Length);
				mesh.SetTriangles(new Il2CppStructArray<int>(array5), m);
			}
		}
		if (normals == null)
		{
			mesh.RecalculateNormals();
		}
		if (tangents == null && uv != null)
		{
			mesh.RecalculateTangents();
		}
		mesh.RecalculateBounds();
		return mesh;
	}
}
