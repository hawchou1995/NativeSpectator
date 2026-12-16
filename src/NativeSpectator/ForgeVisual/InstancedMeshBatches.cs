using System;
using System.Collections.Generic;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public static class InstancedMeshBatches
{
	private sealed class Chunk
	{
		internal readonly Il2CppStructArray<Matrix4x4> World = new Il2CppStructArray<Matrix4x4>(1023L);

		internal Matrix4x4[] Local = Array.Empty<Matrix4x4>();

		internal int Count;

		internal Bounds LocalBounds;

		internal Bounds WorldBounds;
	}

	private sealed class Group
	{
		internal Transform Anchor;

		internal Mesh Mesh;

		internal Material?[] Materials = Array.Empty<Material>();

		internal bool[]? ShadowOnly;

		internal int SubMeshes;

		internal int? Layer;

		internal Material?[]? FirstPerson;

		internal bool OnFirstPersonItem;

		internal ItemEquippable? Item;

		internal int SeenLayer = -1;

		internal bool Instanced;

		internal Chunk[] Chunks = Array.Empty<Chunk>();

		internal Matrix4x4 Last;

		internal bool HasLast;

		internal GameObject? AnchorObject;
	}

	public const int ChunkSize = 1023;

	private static readonly List<Group> Groups = new List<Group>();

	private static readonly Il2CppStructArray<Plane> Planes = new Il2CppStructArray<Plane>(6L);

	public static Action<string>? ViewReport { get; set; }

	public static void Register(Transform anchor, List<InstancedDraw> draws, int? layer = null, bool instanced = true)
	{
		Dictionary<(IntPtr, Material[], bool[]), List<Matrix4x4>> dictionary = new Dictionary<(IntPtr, Material[], bool[]), List<Matrix4x4>>();
		foreach (InstancedDraw draw in draws)
		{
			if (!(draw.Mesh == null))
			{
				(IntPtr, Material[], bool[]) key = (draw.Mesh.Pointer, draw.Materials, draw.ShadowOnly);
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<Matrix4x4>());
				}
				value.Add(draw.Local);
			}
		}
		foreach (InstancedDraw draw2 in draws)
		{
			if (draw2.Mesh == null || !dictionary.Remove((draw2.Mesh.Pointer, draw2.Materials, draw2.ShadowOnly), out var value2))
			{
				continue;
			}
			if (instanced)
			{
				Material[] materials = draw2.Materials;
				foreach (Material material in materials)
				{
					if (material != null)
					{
						material.enableInstancing = true;
					}
				}
			}
			value2.Sort((Matrix4x4 a, Matrix4x4 b) => a.m03.CompareTo(b.m03));
			Chunk[] array = new Chunk[(value2.Count + 1023 - 1) / 1023];
			for (int j = 0; j < array.Length; j++)
			{
				Chunk chunk = (array[j] = new Chunk());
				chunk.Count = Math.Min(1023, value2.Count - j * 1023);
				chunk.Local = new Matrix4x4[chunk.Count];
				value2.CopyTo(j * 1023, chunk.Local, 0, chunk.Count);
				chunk.LocalBounds = Enclose(draw2.Mesh.bounds, chunk.Local, chunk.Count, Matrix4x4.identity);
				for (int k = 0; k < chunk.Count; k++)
				{
					chunk.World[k] = chunk.Local[k];
				}
			}
			Groups.Add(new Group
			{
				Anchor = anchor,
				Mesh = draw2.Mesh,
				Materials = draw2.Materials,
				ShadowOnly = draw2.ShadowOnly,
				Chunks = array,
				SubMeshes = Math.Min(draw2.Mesh.subMeshCount, draw2.Materials.Length),
				Layer = layer,
				Instanced = instanced
			});
		}
	}

	public static void Draw()
	{
		if (Groups.Count == 0)
		{
			return;
		}
		Camera eyeCamera = Scene.EyeCamera;
		if (eyeCamera != null)
		{
			GeometryUtility.CalculateFrustumPlanes(eyeCamera, Planes);
		}
		for (int num = Groups.Count - 1; num >= 0; num--)
		{
			Group group = Groups[num];
			if (NativeObjects.Gone(group.Anchor))
			{
				Groups.RemoveAt(num);
			}
			else
			{
				Group group2 = group;
				GameObject gameObject = group2.AnchorObject ?? (group2.AnchorObject = group.Anchor.gameObject);
				if (gameObject.activeInHierarchy)
				{
					int num2 = group.Layer ?? gameObject.layer;
					ItemEquippable item = group.Item;
					if (num2 != group.SeenLayer || (item != null && NativeObjects.Gone(item)))
					{
						group.SeenLayer = num2;
						item = (group.Item = group.Anchor.GetComponentInParent<ItemEquippable>());
						group.OnFirstPersonItem = item != null && item.IsFirstPerson;
						if (item != null)
						{
							ReportView(group, num2);
						}
					}
					else if (item != null)
					{
						bool isFirstPerson = item.IsFirstPerson;
						if (isFirstPerson != group.OnFirstPersonItem)
						{
							group.OnFirstPersonItem = isFirstPerson;
							ReportView(group, (isFirstPerson && !group.Layer.HasValue) ? 12 : num2);
						}
					}
					if (group.OnFirstPersonItem && !group.Layer.HasValue)
					{
						num2 = 12;
					}
					bool flag = group.OnFirstPersonItem || num2 == 12;
					object obj;
					if (!flag)
					{
						obj = group.Materials;
					}
					else
					{
						group2 = group;
						obj = group2.FirstPerson ?? (group2.FirstPerson = Array.ConvertAll(group.Materials, LitMaterial.FirstPerson));
					}
					Material[] array = (Material[])obj;
					Matrix4x4 localToWorldMatrix = group.Anchor.localToWorldMatrix;
					bool flag2 = !group.HasLast || !Vec.Same(localToWorldMatrix, group.Last);
					if (flag2)
					{
						group.Last = localToWorldMatrix;
						group.HasLast = true;
					}
					Chunk[] chunks = group.Chunks;
					foreach (Chunk chunk in chunks)
					{
						if (flag2)
						{
							for (int j = 0; j < chunk.Count; j++)
							{
								chunk.World[j] = Vec.Multiply(localToWorldMatrix, chunk.Local[j]);
							}
							chunk.WorldBounds = Transformed(chunk.LocalBounds, localToWorldMatrix);
						}
						if (eyeCamera != null && !GeometryUtility.TestPlanesAABB(Planes, chunk.WorldBounds))
						{
							continue;
						}
						for (int k = 0; k < group.SubMeshes; k++)
						{
							Material material = array[k];
							if (material == null)
							{
								continue;
							}
							bool[]? shadowOnly = group.ShadowOnly;
							bool flag3 = shadowOnly != null && shadowOnly[k];
							if (group.Instanced)
							{
								Graphics.DrawMeshInstanced(group.Mesh, k, material, chunk.World, chunk.Count, null, flag3 ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off, receiveShadows: false, num2);
								continue;
							}
							bool flag4 = !flag;
							ShadowCastingMode castShadows = (flag3 ? ShadowCastingMode.ShadowsOnly : (flag4 ? ShadowCastingMode.On : ShadowCastingMode.Off));
							for (int l = 0; l < chunk.Count; l++)
							{
								Graphics.DrawMesh(group.Mesh, chunk.World[l], material, num2, null, k, null, castShadows, flag4);
							}
						}
					}
				}
			}
		}
	}

	public static void Clear()
	{
		Groups.Clear();
	}

	private static void ReportView(Group group, int layer)
	{
		ViewReport?.Invoke("model-draw-view: anchor=" + group.Anchor.name + " parent=" + ((group.Anchor.parent != null) ? group.Anchor.parent.name : "none") + " layer=" + layer + " firstPerson=" + group.OnFirstPersonItem);
	}

	private static Bounds Enclose(Bounds mesh, Matrix4x4[] matrices, int count, Matrix4x4 outer)
	{
		Bounds into = default(Bounds);
		int count2 = 0;
		for (int i = 0; i < count; i++)
		{
			Models.Encapsulate(ref into, ref count2, Vec.Multiply(outer, matrices[i]), mesh);
		}
		return into;
	}

	private static Bounds Transformed(Bounds local, Matrix4x4 matrix)
	{
		Bounds into = default(Bounds);
		int count = 0;
		Models.Encapsulate(ref into, ref count, matrix, local);
		return into;
	}
}
