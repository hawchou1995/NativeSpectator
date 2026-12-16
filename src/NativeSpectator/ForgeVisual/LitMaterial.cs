using System;
using System.Collections.Generic;
using ForgeCore;
using Player;
using UnityEngine;

namespace ForgeVisual;

public static class LitMaterial
{
	public const string ShaderName = "Cell/Player/CustomGearShader";

	private static readonly int MainTex = Shader.PropertyToID("_MainTex");

	private static readonly int MetallicMap = Shader.PropertyToID("_MetallicGlossMap");

	private static readonly int ShadingType = Shader.PropertyToID("_ShadingType");

	private static readonly int IsGear = Shader.PropertyToID("_IsCustomGearMaterial");

	private static readonly int Cutoff = Shader.PropertyToID("_Cutoff");

	private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");

	private static readonly int UseNormalMap = Shader.PropertyToID("_UseNormalMap");

	private static readonly int SupportsFps = Shader.PropertyToID("_SupportsFPSRendering");

	private static readonly string FpsKeyword = PlayerBackpackManager.ENABLE_FPS_RENDERING;

	public const string GlassShaderName = "GTFO/Glass";

	private static readonly Dictionary<IntPtr, (Material Source, Material Copy)> WorldCopies = new Dictionary<IntPtr, (Material, Material)>();

	private static readonly Dictionary<IntPtr, (Material Source, Material Copy)> FirstPersonCopies = new Dictionary<IntPtr, (Material, Material)>();

	public static Material? Create(string name, Texture albedo, Texture metallicSmooth, bool cutout, float cutoff, out string? why)
	{
		why = null;
		Shader shader = Shaders.Find("Cell/Player/CustomGearShader");
		if (shader == null)
		{
			why = "the game's gear shader is not loaded yet";
			return null;
		}
		if (cutout && (shader = Shaders.LitCutout) == null)
		{
			why = "ForgeVisual's cut-out shader could not be loaded (logged)";
			return null;
		}
		Material material = new Material(shader)
		{
			name = name
		};
		if (cutout)
		{
			material.SetFloat(Cutoff, cutoff);
			material.renderQueue = 2450;
		}
		material.SetTexture(MainTex, albedo);
		material.SetTexture(MetallicMap, metallicSmooth);
		material.SetFloat(ShadingType, 4f);
		material.SetFloat(IsGear, 1f);
		return material;
	}

	public static Material? Glass(string name, Color tint)
	{
		Shader shader = Shaders.Find("GTFO/Glass");
		if (shader == null)
		{
			return null;
		}
		Material material = new Material(shader);
		material.name = name;
		material.color = tint;
		material.renderQueue = 3000;
		material.SetFloat(SupportsFps, 1f);
		material.SetFloat("_Smoothness", 0.1f);
		material.SetFloat("_Metallic", 0f);
		material.SetFloat("_FresnelAlpha", 0f);
		return material;
	}

	public static Material FirstPersonCopy(Material world)
	{
		Material obj = new Material(world)
		{
			name = world.name + " (first person)"
		};
		SetFirstPerson(obj, on: true);
		return obj;
	}

	public static void SetFirstPerson(Material material, bool on)
	{
		material.SetFloat(SupportsFps, 1f);
		if (on)
		{
			material.EnableKeyword(FpsKeyword);
		}
		else
		{
			material.DisableKeyword(FpsKeyword);
		}
	}

	public static bool IsFirstPerson(Material material)
	{
		return material.IsKeywordEnabled(FpsKeyword);
	}

	internal static Material ForWorld(Material material)
	{
		if (!IsFirstPerson(material))
		{
			return material;
		}
		return KeptCopy(WorldCopies, material, delegate(Material source)
		{
			Material material2 = new Material(source);
			material2.name = source.name + " (world)";
			material2.DisableKeyword(FpsKeyword);
			return material2;
		});
	}

	internal static void SweepDead()
	{
		Sweep(WorldCopies);
		Sweep(FirstPersonCopies);
	}

	private static void Sweep(Dictionary<IntPtr, (Material Source, Material Copy)> cache)
	{
		List<IntPtr> list = null;
		foreach (KeyValuePair<IntPtr, (Material, Material)> item3 in cache)
		{
			item3.Deconstruct(out var key, out var value);
			IntPtr item = key;
			if (value.Item1 == null)
			{
				(list ?? (list = new List<IntPtr>())).Add(item);
			}
		}
		if (list == null)
		{
			return;
		}
		foreach (IntPtr item4 in list)
		{
			Material item2 = cache[item4].Copy;
			cache.Remove(item4);
			if (item2 != null)
			{
				UnityEngine.Object.Destroy(item2);
			}
		}
	}

	public static Material? FirstPerson(Material? world)
	{
		if (!(world == null))
		{
			return KeptCopy(FirstPersonCopies, world, FirstPersonCopy);
		}
		return null;
	}

	internal static Material KeptCopy(Dictionary<IntPtr, (Material Source, Material Copy)> cache, Material source, Func<Material, Material> make)
	{
		(Material, Material) value;
		bool flag = cache.TryGetValue(source.Pointer, out value);
		if (flag && value.Item1 != null && value.Item2 != null)
		{
			return value.Item2;
		}
		if (flag && value.Item2 != null)
		{
			UnityEngine.Object.Destroy(value.Item2);
		}
		Material material = Assets.Keep(make(source));
		cache[source.Pointer] = (source, material);
		return material;
	}

	public static void SetRelief(Material material, Texture normal)
	{
		material.SetTexture(BumpMap, normal);
		if (material.HasProperty(UseNormalMap))
		{
			material.SetFloat(UseNormalMap, 1f);
		}
	}
}
