using System;
using System.IO;
using Player;
using UnityEngine;

namespace ForgeVisual;

public static class Procedural
{
	private const string CatalogResource = "ForgeVisual.Data.fx-programs.json";

	private static ProceduralCatalog? _catalog;

	internal static readonly int ProgramId = Shader.PropertyToID("_Program");

	internal static readonly int P0 = Shader.PropertyToID("_FxP0");

	internal static readonly int P1 = Shader.PropertyToID("_FxP1");

	internal static readonly int Xf = Shader.PropertyToID("_FxXf");

	internal static readonly int TimeId = Shader.PropertyToID("_FxTime");

	internal static readonly int View = Shader.PropertyToID("_FxView");

	internal static readonly int Unwrap = Shader.PropertyToID("_FxUnwrap");

	internal static readonly int Src = Shader.PropertyToID("_Src");

	internal static readonly int Dst = Shader.PropertyToID("_Dst");

	internal static readonly int ZTest = Shader.PropertyToID("_ZTest");

	internal static readonly int Cull = Shader.PropertyToID("_Cull");

	internal static readonly int FpsWeight = Shader.PropertyToID("_FPSWeight");

	internal static readonly int[] ColourIds = new int[4]
	{
		Shader.PropertyToID("_FxC0"),
		Shader.PropertyToID("_FxC1"),
		Shader.PropertyToID("_FxC2"),
		Shader.PropertyToID("_FxC3")
	};

	public static ProceduralCatalog Catalog => _catalog ?? (_catalog = ReadCatalog());

	private static ProceduralCatalog ReadCatalog()
	{
		using Stream stream = typeof(Procedural).Assembly.GetManifestResourceStream("ForgeVisual.Data.fx-programs.json") ?? throw new InvalidDataException("ForgeVisual is built without Data/fx-programs.json.");
		using StreamReader streamReader = new StreamReader(stream);
		return ProceduralCatalog.Parse(streamReader.ReadToEnd());
	}

	public static Material? CreateMaterial(FxBlend blend, bool firstPerson, string name)
	{
		Shader procedural = Shaders.Procedural;
		if (procedural == null)
		{
			return null;
		}
		Material material = new Material(procedural)
		{
			name = name,
			hideFlags = HideFlags.HideAndDontSave
		};
		bool flag = blend == FxBlend.Additive;
		material.SetFloat(Src, 5f);
		material.SetFloat(Dst, flag ? 1 : 10);
		material.SetFloat(ZTest, 4f);
		material.SetFloat(Cull, 0f);
		material.SetFloat(Unwrap, 0f);
		if (firstPerson)
		{
			material.SetFloat(FpsWeight, 1f);
			material.EnableKeyword(PlayerBackpackManager.ENABLE_FPS_RENDERING);
		}
		return material;
	}

	public static ProceduralPainter? Painter(Mesh mesh, int submesh, RenderTexture target, ProceduralLook look, string label, FxBlend? over = null)
	{
		if (mesh == null || target == null || look == null)
		{
			throw new ArgumentNullException((mesh == null) ? "mesh" : ((target == null) ? "target" : "look"));
		}
		if (submesh < 0 || submesh >= mesh.subMeshCount)
		{
			throw new ArgumentOutOfRangeException("submesh", submesh, "the mesh has " + mesh.subMeshCount + " submeshes");
		}
		Shader procedural = Shaders.Procedural;
		if (procedural == null)
		{
			return null;
		}
		Material material = new Material(procedural)
		{
			name = "ForgeVisual procedural " + label,
			hideFlags = HideFlags.HideAndDontSave
		};
		material.SetFloat(Src, (!over.HasValue) ? 1 : 5);
		material.SetFloat(Dst, over.HasValue ? ((over == FxBlend.Additive) ? 1 : 10) : 0);
		material.SetFloat(ZTest, 8f);
		material.SetFloat(Cull, 0f);
		material.SetFloat(Unwrap, 1f);
		return new ProceduralPainter(mesh, submesh, target, look, material, label, !over.HasValue);
	}

	public static void SetTime(Material material, float time)
	{
		material.SetFloat(TimeId, time);
	}
}
