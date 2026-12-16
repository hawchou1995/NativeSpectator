using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public static class SurfaceLook
{
	private const string ColorName = "_Color";

	private static readonly int ColorId = Shader.PropertyToID("_Color");

	private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");

	private static readonly int MetallicGlossMap = Shader.PropertyToID("_MetallicGlossMap");

	public static int PrimaryBone(int bone0, float weight0, int bone1, float weight1, int bone2, float weight2, int bone3, float weight3)
	{
		int result = -1;
		float num = 0f;
		if (weight0 > num)
		{
			num = weight0;
			result = bone0;
		}
		if (weight1 > num)
		{
			num = weight1;
			result = bone1;
		}
		if (weight2 > num)
		{
			num = weight2;
			result = bone2;
		}
		if (weight3 > num)
		{
			result = bone3;
		}
		return result;
	}

	public static int[] VertexGroups(int[] primaryBone, int[] groupOfBone, int fallback)
	{
		int[] array = new int[primaryBone.Length];
		for (int i = 0; i < array.Length; i++)
		{
			int num = primaryBone[i];
			array[i] = ((num >= 0 && num < groupOfBone.Length) ? groupOfBone[num] : fallback);
		}
		return array;
	}

	public static int[][] Split(int[] triangles, int[] vertexGroup, int groupCount)
	{
		if (triangles.Length % 3 != 0)
		{
			throw new ArgumentException("a triangle list holds whole triangles", "triangles");
		}
		int[] array = new int[groupCount];
		int[] array2 = new int[triangles.Length / 3];
		for (int i = 0; i < array2.Length; i++)
		{
			int num = vertexGroup[triangles[i * 3]];
			int num2 = vertexGroup[triangles[i * 3 + 1]];
			int num3 = vertexGroup[triangles[i * 3 + 2]];
			array[array2[i] = ((num == num2 || num == num3) ? num : ((num2 == num3) ? num2 : num))]++;
		}
		int[][] array3 = new int[groupCount][];
		for (int j = 0; j < groupCount; j++)
		{
			array3[j] = new int[array[j] * 3];
		}
		int[] array4 = new int[groupCount];
		for (int k = 0; k < array2.Length; k++)
		{
			int num4 = array2[k];
			Array.Copy(triangles, k * 3, array3[num4], array4[num4], 3);
			array4[num4] += 3;
		}
		return array3;
	}

	public static string SplitKey(int[]? groupOfBone, int groupCount, bool[]? hiddenGroup, bool[]? hiddenSubMesh)
	{
		StringBuilder stringBuilder = new StringBuilder(16 + ((groupOfBone != null) ? groupOfBone.Length : 0));
		if (groupOfBone != null)
		{
			foreach (int num in groupOfBone)
			{
				stringBuilder.Append((char)(48 + num));
			}
		}
		stringBuilder.Append('|').Append(groupCount.ToString(CultureInfo.InvariantCulture));
		if (hiddenGroup != null)
		{
			for (int j = 0; j < hiddenGroup.Length; j++)
			{
				if (hiddenGroup[j])
				{
					stringBuilder.Append('g').Append(j);
				}
			}
		}
		if (hiddenSubMesh != null)
		{
			for (int k = 0; k < hiddenSubMesh.Length; k++)
			{
				if (hiddenSubMesh[k])
				{
					stringBuilder.Append('s').Append(k);
				}
			}
		}
		return stringBuilder.ToString();
	}

	public static Material Paint(Material source, SurfaceAppearance look)
	{
		float[] tint = look.Tint;
		Material material = ((tint != null) ? Recolour(source, tint) : new Material(source)
		{
			name = source.name + " (Forge look)"
		});
		try
		{
			float[] glowColor = look.GlowColor;
			if (glowColor != null)
			{
				Glow.Write(material, new Color(glowColor[0], glowColor[1], glowColor[2]), look.GlowBrightness * (Glow.IsSurface(material) ? 0.02f : 1f));
			}
			return material;
		}
		catch
		{
			UnityEngine.Object.Destroy(material);
			throw;
		}
	}

	public static void SetShadowOnly(Renderer renderer, bool shadowOnly)
	{
		renderer.shadowCastingMode = ((!shadowOnly) ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly);
	}

	public static bool ReadTint(Material material, out float[] srgb, out float alpha)
	{
		srgb = Array.Empty<float>();
		alpha = 1f;
		if (material == null || !material.HasProperty(ColorId))
		{
			return false;
		}
		Color color = material.GetColor(ColorId);
		srgb = ((!Glow.IsHdr(material, "_Color")) ? new float[3] { color.r, color.g, color.b } : new float[3]
		{
			ColourSpace.ToSrgb(color.r),
			ColourSpace.ToSrgb(color.g),
			ColourSpace.ToSrgb(color.b)
		});
		alpha = color.a;
		return true;
	}

	private static Material Recolour(Material source, float[] tint)
	{
		Shader? shader = Shaders.Find("Cell/CellSurface/Default");
		if (shader == null)
		{
			throw new InvalidOperationException("model-surface-shader-unavailable");
		}
		Material material = new Material(shader)
		{
			name = source.name + " (Forge look)"
		};
		try
		{
			if (!material.HasProperty(ColorId))
			{
				throw new InvalidOperationException("model-surface-colour-unavailable");
			}
			CopyTexture(source, material, BumpMap);
			CopyTexture(source, material, MetallicGlossMap);
			float a = (source.HasProperty(ColorId) ? source.GetColor(ColorId).a : 1f);
			material.SetColor(ColorId, Glow.Value(material, "_Color", new Color(tint[0], tint[1], tint[2], a), 1f));
			Glow.Preserve(source, material);
			return material;
		}
		catch
		{
			UnityEngine.Object.Destroy(material);
			throw;
		}
	}

	private static void CopyTexture(Material source, Material target, int property)
	{
		if (source.HasProperty(property) && target.HasProperty(property))
		{
			Texture texture = source.GetTexture(property);
			if (texture != null)
			{
				target.SetTexture(property, texture);
			}
		}
	}

	public static SurfaceSplit? SplitByBones(Mesh mesh, int[]? groupOfBone, int groupCount, int fallbackGroup, bool[]? hiddenGroup, bool[]? hiddenSubMesh, string name, out string reason)
	{
		reason = string.Empty;
		if (!mesh.isReadable)
		{
			reason = name + " mesh is not readable";
			return null;
		}
		int subMeshCount = mesh.subMeshCount;
		for (int i = 0; i < subMeshCount; i++)
		{
			if (mesh.GetSubMesh(i).topology != 0 || mesh.GetBaseVertex(i) != 0)
			{
				reason = name + " submesh " + i + " is not a plain triangle list";
				return null;
			}
		}
		int vertexCount = mesh.vertexCount;
		int[] array;
		if (groupOfBone == null)
		{
			array = new int[vertexCount];
		}
		else
		{
			Il2CppStructArray<BoneWeight> boneWeights = mesh.boneWeights;
			if (boneWeights == null || boneWeights.Length == 0)
			{
				reason = name + " has no bone weights";
				return null;
			}
			int[] array2 = new int[boneWeights.Length];
			for (int j = 0; j < array2.Length; j++)
			{
				BoneWeight boneWeight = boneWeights[j];
				array2[j] = PrimaryBone(boneWeight.boneIndex0, boneWeight.weight0, boneWeight.boneIndex1, boneWeight.weight1, boneWeight.boneIndex2, boneWeight.weight2, boneWeight.boneIndex3, boneWeight.weight3);
			}
			array = VertexGroups(array2, groupOfBone, fallbackGroup);
		}
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		List<int[]> list3 = new List<int[]>();
		for (int k = 0; k < subMeshCount; k++)
		{
			if (hiddenSubMesh != null && k < hiddenSubMesh.Length && hiddenSubMesh[k])
			{
				continue;
			}
			Il2CppStructArray<int> triangles = mesh.GetTriangles(k);
			int[] array3 = new int[triangles.Length];
			for (int l = 0; l < array3.Length; l++)
			{
				int num = triangles[l];
				if (num < 0 || num >= array.Length)
				{
					reason = name + " submesh " + k + " names vertex " + num + " of " + array.Length;
					return null;
				}
				array3[l] = num;
			}
			if (array3.Length % 3 != 0)
			{
				reason = name + " submesh " + k + " is not whole triangles";
				return null;
			}
			int[][] array4 = Split(array3, array, groupCount);
			for (int m = 0; m < array4.Length; m++)
			{
				if (array4[m].Length != 0 && (hiddenGroup == null || m >= hiddenGroup.Length || !hiddenGroup[m]))
				{
					list.Add(k);
					list2.Add(m);
					list3.Add(array4[m]);
				}
			}
		}
		if (list3.Count == 0)
		{
			reason = name + " has nothing left to draw";
			return null;
		}
		Mesh mesh2 = UnityEngine.Object.Instantiate(mesh);
		mesh2.subMeshCount = list3.Count;
		for (int n = 0; n < list3.Count; n++)
		{
			mesh2.SetTriangles(new Il2CppStructArray<int>(list3[n]), n, calculateBounds: false, 0);
		}
		mesh2.bounds = mesh.bounds;
		return new SurfaceSplit(mesh, mesh2, list.ToArray(), list2.ToArray());
	}

	public static SurfaceSplit? LeaveOutSlots(Renderer renderer, Material[] materials, bool[] hiddenSlot, out string reason)
	{
		SkinnedMeshRenderer skinnedMeshRenderer = renderer.TryCast<SkinnedMeshRenderer>();
		MeshFilter meshFilter = ((skinnedMeshRenderer == null) ? renderer.GetComponent<MeshFilter>() : null);
		Mesh mesh = ((skinnedMeshRenderer != null) ? skinnedMeshRenderer.sharedMesh : ((meshFilter != null) ? meshFilter.sharedMesh : null));
		if (mesh == null)
		{
			reason = "no mesh";
			return null;
		}
		if (mesh.subMeshCount != materials.Length)
		{
			reason = materials.Length + " slots for " + mesh.subMeshCount + " submeshes";
			return null;
		}
		SurfaceSplit surfaceSplit = SplitByBones(mesh, null, 1, 0, null, hiddenSlot, renderer.name, out reason);
		if (surfaceSplit == null)
		{
			return null;
		}
		bool[] array = new bool[hiddenSlot.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = !hiddenSlot[i];
		}
		SurfaceSplit surfaceSplit2 = SplitByBones(mesh, null, 1, 0, null, array, renderer.name, out reason);
		if (surfaceSplit2 == null)
		{
			surfaceSplit.Destroy();
			return null;
		}
		surfaceSplit.Shadow = surfaceSplit2;
		surfaceSplit.ShadowObject = ShadowTwin(renderer, surfaceSplit2, materials);
		Material[] array2 = new Material[surfaceSplit.OriginSubMesh.Length];
		for (int j = 0; j < array2.Length; j++)
		{
			array2[j] = materials[surfaceSplit.OriginSubMesh[j]];
		}
		if (skinnedMeshRenderer != null)
		{
			skinnedMeshRenderer.sharedMesh = surfaceSplit.Result;
		}
		else
		{
			meshFilter.sharedMesh = surfaceSplit.Result;
		}
		renderer.sharedMaterials = array2;
		return surfaceSplit;
	}

	public static GameObject ShadowTwin(Renderer renderer, SurfaceSplit split, Material[] materials)
	{
		GameObject gameObject = new GameObject(renderer.name + " (Forge shadow)")
		{
			layer = renderer.gameObject.layer
		};
		gameObject.transform.SetParent(renderer.transform, worldPositionStays: false);
		Material[] array = new Material[split.OriginSubMesh.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = materials[split.OriginSubMesh[i]];
		}
		SkinnedMeshRenderer skinnedMeshRenderer = renderer.TryCast<SkinnedMeshRenderer>();
		Renderer renderer2;
		if ((object)skinnedMeshRenderer != null)
		{
			SkinnedMeshRenderer skinnedMeshRenderer2 = gameObject.AddComponent<SkinnedMeshRenderer>();
			skinnedMeshRenderer2.sharedMesh = split.Result;
			skinnedMeshRenderer2.bones = skinnedMeshRenderer.bones;
			skinnedMeshRenderer2.rootBone = skinnedMeshRenderer.rootBone;
			skinnedMeshRenderer2.localBounds = skinnedMeshRenderer.localBounds;
			renderer2 = skinnedMeshRenderer2;
		}
		else
		{
			gameObject.AddComponent<MeshFilter>().sharedMesh = split.Result;
			renderer2 = gameObject.AddComponent<MeshRenderer>();
		}
		renderer2.sharedMaterials = array;
		SetShadowOnly(renderer2, shadowOnly: true);
		return gameObject;
	}

	public static void PutBack(Renderer renderer, SurfaceSplit split)
	{
		if (split.ShadowObject != null)
		{
			UnityEngine.Object.Destroy(split.ShadowObject);
			split.ShadowObject = null;
		}
		SkinnedMeshRenderer skinnedMeshRenderer = renderer.TryCast<SkinnedMeshRenderer>();
		if (skinnedMeshRenderer != null)
		{
			if (skinnedMeshRenderer.sharedMesh == split.Result)
			{
				skinnedMeshRenderer.sharedMesh = split.Source;
			}
			return;
		}
		MeshFilter component = renderer.GetComponent<MeshFilter>();
		if (component != null && component.sharedMesh == split.Result)
		{
			component.sharedMesh = split.Source;
		}
	}

	public static void SetDrawn(Renderer renderer, bool drawn)
	{
		HeldOff.SetUnder(renderer, !drawn);
	}
}
