using System;
using System.Collections.Generic;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public sealed class OwnBodyCut : IDisposable
{
	private static readonly List<OwnBodyCut> Live = new List<OwnBodyCut>();

	private readonly SkinnedMeshRenderer _renderer;

	private static int _views;

	private readonly Mesh _whole;

	private readonly Mesh _cut;

	private static readonly MaterialPropertyBlock Empty = new MaterialPropertyBlock();

	private static readonly MaterialPropertyBlock NoOutline = Blocked();

	private OwnBodyCut(SkinnedMeshRenderer renderer, Mesh whole, Mesh cut)
	{
		_renderer = renderer;
		_whole = whole;
		_cut = cut;
		if (_views == 0)
		{
			Swap(_whole, _cut);
		}
		Live.Add(this);
	}

	internal static OwnBodyCut? Make(SkinnedMeshRenderer renderer, IReadOnlyList<Transform> leftOut)
	{
		Mesh sharedMesh = renderer.sharedMesh;
		if (sharedMesh == null)
		{
			return null;
		}
		Il2CppReferenceArray<Transform> bones = renderer.bones;
		HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
		foreach (Transform item in leftOut)
		{
			if (item != null)
			{
				hashSet.Add(item.Pointer);
			}
		}
		bool[] array = new bool[bones.Length];
		for (int i = 0; i < bones.Length; i++)
		{
			array[i] = true;
			Transform transform = bones[i];
			while (transform != null)
			{
				if (hashSet.Contains(transform.Pointer))
				{
					array[i] = false;
					break;
				}
				transform = transform.parent;
			}
		}
		BoneWeight[] array2 = Il2CppArrays.ToManaged(sharedMesh.boneWeights);
		Weights4[] array3 = new Weights4[array2.Length];
		for (int j = 0; j < array2.Length; j++)
		{
			BoneWeight boneWeight = array2[j];
			array3[j] = new Weights4
			{
				I0 = boneWeight.boneIndex0,
				I1 = boneWeight.boneIndex1,
				I2 = boneWeight.boneIndex2,
				I3 = boneWeight.boneIndex3,
				W0 = boneWeight.weight0,
				W1 = boneWeight.weight1,
				W2 = boneWeight.weight2,
				W3 = boneWeight.weight3
			};
		}
		bool[] keep = MeshCut.KeepVertices(array3, array);
		Vector3[] array4 = Il2CppArrays.ToManaged(sharedMesh.vertices);
		float[] array5 = new float[array4.Length * 3];
		for (int k = 0; k < array4.Length; k++)
		{
			ref float reference = ref array5[k * 3];
			ref float reference2 = ref array5[k * 3 + 1];
			ref float reference3 = ref array5[k * 3 + 2];
			float x = array4[k].x;
			float y = array4[k].y;
			float z = array4[k].z;
			reference = x;
			reference2 = y;
			reference3 = z;
		}
		Vector3[] array6 = Il2CppArrays.ToManaged(sharedMesh.normals);
		float[] array7 = new float[array6.Length * 3];
		for (int l = 0; l < array6.Length; l++)
		{
			ref float reference2 = ref array7[l * 3];
			ref float reference = ref array7[l * 3 + 1];
			ref float reference4 = ref array7[l * 3 + 2];
			float z = array6[l].x;
			float y = array6[l].y;
			float x = array6[l].z;
			reference2 = z;
			reference = y;
			reference4 = x;
		}
		Mesh mesh = UnityEngine.Object.Instantiate(sharedMesh);
		mesh.name = sharedMesh.name + ".first-person";
		for (int m = 0; m < sharedMesh.subMeshCount; m++)
		{
			int[] triangles = MeshCut.KeepTriangles(Il2CppArrays.ToManaged(sharedMesh.GetTriangles(m)), keep);
			mesh.SetTriangles(Il2CppArrays.ToGame(MeshCut.WithoutBackCopies(triangles, array5, array7)), m, calculateBounds: true);
		}
		return new OwnBodyCut(renderer, sharedMesh, mesh);
	}

	private void Swap(Mesh from, Mesh to)
	{
		if (_renderer == null || _renderer.WasCollected)
		{
			return;
		}
		foreach (SkinnedMeshRenderer componentsInChild in _renderer.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true))
		{
			if (!(componentsInChild.sharedMesh == null) && !(componentsInChild.sharedMesh.Pointer != from.Pointer))
			{
				componentsInChild.sharedMesh = to;
				Outline(componentsInChild, to.Pointer != _cut.Pointer);
			}
		}
	}

	private static void Outline(Renderer r, bool drawn)
	{
		for (int i = 0; i < r.sharedMaterials.Length; i++)
		{
			r.SetPropertyBlock(drawn ? Empty : NoOutline, i);
		}
	}

	internal static void Made(Renderer renderer, Renderer copy)
	{
		if (_views > 0)
		{
			return;
		}
		foreach (OwnBodyCut item in Live)
		{
			if (item._renderer != null && !item._renderer.WasCollected && item._renderer.Pointer == renderer.Pointer)
			{
				Outline(copy, drawn: false);
			}
		}
	}

	private static MaterialPropertyBlock Blocked()
	{
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		materialPropertyBlock.SetFloat(Shader.PropertyToID("_OutlineWidth"), 0f);
		return materialPropertyBlock;
	}

	internal static void ShowWhole(bool whole)
	{
		bool flag = _views > 0;
		_views = Math.Max(0, _views + (whole ? 1 : (-1)));
		if (flag == _views > 0)
		{
			return;
		}
		Live.RemoveAll((OwnBodyCut c) => c._renderer == null || c._renderer.WasCollected);
		foreach (OwnBodyCut item in Live)
		{
			item.Swap(flag ? item._whole : item._cut, flag ? item._cut : item._whole);
		}
	}

	public void Dispose()
	{
		if (Live.Remove(this))
		{
			if (_views == 0)
			{
				Swap(_cut, _whole);
			}
			if (_cut != null && !_cut.WasCollected)
			{
				UnityEngine.Object.Destroy(_cut);
			}
		}
	}
}
