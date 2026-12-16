using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public static class Glow
{
	internal const string EmissionColorName = "_EmissionColor";

	public const string EmissiveColorName = "_EmissiveColor";

	internal static readonly int EmissiveColor = Shader.PropertyToID("_EmissiveColor");

	internal static readonly int EmissiveMap = Shader.PropertyToID("_EmissiveMap");

	internal static readonly int EnableEmissive = Shader.PropertyToID("_EnableEmissive");

	public const string SurfaceShader = "Cell/CellSurface/Default";

	public const float SurfaceEmissionPerBrightness = 0.02f;

	private const string EmissionKeyword = "_EMISSION";

	private const string EmissiveKeyword = "ENABLE_EMISSIVE";

	private const string SelfIllumKeyword = "ENABLE_SELF_ILLUM";

	private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

	private static readonly int EmissionMap = Shader.PropertyToID("_EmissionMap");

	private static readonly Dictionary<(int Shader, string Property), bool> HdrProperties = new Dictionary<(int, string), bool>();

	public static GlowHandle? For(Renderer renderer, GlowMode mode = GlowMode.Lit)
	{
		if (renderer == null || renderer.WasCollected)
		{
			throw new ArgumentNullException("renderer");
		}
		return Build(new Renderer[1] { renderer }, mode, renderer.name);
	}

	public static GlowHandle? For(GameObject root, GlowMode mode = GlowMode.Lit)
	{
		if (root == null || root.WasCollected)
		{
			throw new ArgumentNullException("root");
		}
		return Build(root.GetComponentsInChildren<Renderer>(includeInactive: true), mode, root.name);
	}

	private static GlowHandle? Build(IList<Renderer> renderers, GlowMode mode, string what)
	{
		List<Material> list = new List<Material>();
		List<(Renderer, Material[])> list2 = new List<(Renderer, Material[])>();
		foreach (Renderer renderer in renderers)
		{
			if (renderer == null || renderer.WasCollected)
			{
				continue;
			}
			Il2CppReferenceArray<Material> sharedMaterials = renderer.sharedMaterials;
			Material[] array = new Material[sharedMaterials.Length];
			bool flag = false;
			for (int i = 0; i < sharedMaterials.Length; i++)
			{
				Material material = (array[i] = sharedMaterials[i]);
				if (material == null || !material.HasProperty(EmissiveColor))
				{
					continue;
				}
				bool flag2 = material.HasProperty(EmissiveMap) && material.GetTexture(EmissiveMap) != null;
				if (mode == GlowMode.Lit && !flag2)
				{
					continue;
				}
				Material material2 = new Material(material)
				{
					name = material.name + " (glow)"
				};
				if (mode == GlowMode.Whole)
				{
					material2.SetTexture(EmissiveMap, SolidTextures.White);
					if (material2.HasProperty(EnableEmissive))
					{
						material2.SetFloat(EnableEmissive, 1f);
					}
					material2.EnableKeyword("ENABLE_EMISSIVE");
				}
				list.Add(material2);
				sharedMaterials[i] = material2;
				flag = true;
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
				list2.Add((renderer, array));
			}
		}
		if (list.Count != 0)
		{
			return new GlowHandle(list.ToArray(), list2.ToArray());
		}
		Plugin.Logger.ErrorOnce("visual-glow-has-no-material", "ForgeVisual glow: " + what + " has no material that can glow" + ((mode == GlowMode.Lit) ? " (none has an emission map)" : "") + ".");
		return null;
	}

	public static bool IsSurface(Material material)
	{
		if (material.shader != null)
		{
			return material.shader.name == "Cell/CellSurface/Default";
		}
		return false;
	}

	public static bool IsHdr(Material material, string property)
	{
		Shader shader = material.shader;
		if (shader == null)
		{
			return false;
		}
		(int, string) key = (shader.GetInstanceID(), property);
		if (!HdrProperties.TryGetValue(key, out var value))
		{
			int num = shader.FindPropertyIndex(property);
			value = (HdrProperties[key] = num >= 0 && (shader.GetPropertyFlags(num) & ShaderPropertyFlags.HDR) != 0);
		}
		return value;
	}

	public static Color Value(Material material, string property, Color srgb, float gain)
	{
		bool hdr = IsHdr(material, property);
		Color result = new Color(ColourSpace.Glow(srgb.r, gain, hdr), ColourSpace.Glow(srgb.g, gain, hdr), ColourSpace.Glow(srgb.b, gain, hdr), srgb.a);
		if (!float.IsFinite(result.r) || !float.IsFinite(result.g) || !float.IsFinite(result.b))
		{
			throw new InvalidOperationException("model-appearance-colour-range");
		}
		return result;
	}

	public static void Write(Material material, Color emission, Texture? map = null)
	{
		Write(material, emission, emission, map);
	}

	public static void Write(Material material, Color srgb, float gain, Texture? map = null)
	{
		Write(material, Value(material, "_EmissionColor", srgb, gain), Value(material, "_EmissiveColor", srgb, gain), map);
	}

	private static void Write(Material material, Color standard, Color game, Texture? map)
	{
		bool flag = false;
		if (material.HasProperty(EmissionColor))
		{
			material.SetColor(EmissionColor, standard);
			if (material.HasProperty(EmissionMap))
			{
				material.SetTexture(EmissionMap, map ?? SolidTextures.White);
			}
			material.EnableKeyword("_EMISSION");
			flag = true;
		}
		if (material.HasProperty(EmissiveColor))
		{
			material.SetColor(EmissiveColor, game);
			if (material.HasProperty(EmissiveMap))
			{
				material.SetTexture(EmissiveMap, map ?? SolidTextures.White);
			}
			if (material.HasProperty(EnableEmissive))
			{
				material.SetFloat(EnableEmissive, 1f);
			}
			material.EnableKeyword(IsSurface(material) ? "ENABLE_SELF_ILLUM" : "ENABLE_EMISSIVE");
			flag = true;
		}
		if (!flag)
		{
			throw new InvalidOperationException("model-glow-unsupported");
		}
	}

	public static void SetColour(Material material, Color emission)
	{
		if (material.HasProperty(EmissiveColor))
		{
			material.SetColor(EmissiveColor, emission);
		}
		if (material.HasProperty(EmissionColor))
		{
			material.SetColor(EmissionColor, emission);
		}
	}

	public static void Clear(Material material)
	{
		material.DisableKeyword("_EMISSION");
		if (material.HasProperty(EnableEmissive))
		{
			material.SetFloat(EnableEmissive, 0f);
		}
		material.DisableKeyword(IsSurface(material) ? "ENABLE_SELF_ILLUM" : "ENABLE_EMISSIVE");
	}

	public static void Preserve(Material source, Material target)
	{
		Color value;
		Texture texture;
		bool flag;
		if (source.HasProperty(EmissionColor) && source.IsKeywordEnabled("_EMISSION"))
		{
			value = source.GetColor(EmissionColor);
			texture = (source.HasProperty(EmissionMap) ? source.GetTexture(EmissionMap) : null);
			flag = IsHdr(source, "_EmissionColor");
		}
		else
		{
			if (!source.HasProperty(EmissiveColor) || (!source.IsKeywordEnabled("ENABLE_EMISSIVE") && !source.IsKeywordEnabled("ENABLE_SELF_ILLUM")) || (source.HasProperty(EnableEmissive) && source.GetFloat(EnableEmissive) == 0f))
			{
				return;
			}
			value = source.GetColor(EmissiveColor);
			texture = (source.HasProperty(EmissiveMap) ? source.GetTexture(EmissiveMap) : null);
			flag = IsHdr(source, "_EmissiveColor");
		}
		bool flag2 = target.HasProperty(EmissionColor);
		int nameID = (flag2 ? EmissionColor : EmissiveColor);
		int nameID2 = (flag2 ? EmissionMap : EmissiveMap);
		if (!target.HasProperty(nameID))
		{
			throw new InvalidOperationException("model-surface-emission-unavailable");
		}
		bool flag3 = IsHdr(target, flag2 ? "_EmissionColor" : "_EmissiveColor");
		if (flag && !flag3)
		{
			value = new Color(ColourSpace.ToSrgb(value.r), ColourSpace.ToSrgb(value.g), ColourSpace.ToSrgb(value.b), value.a);
		}
		else if (!flag && flag3)
		{
			value = new Color(ColourSpace.ToLinear(value.r), ColourSpace.ToLinear(value.g), ColourSpace.ToLinear(value.b), value.a);
		}
		if (flag2 && IsSurface(source))
		{
			value = new Color(value.r / 0.02f, value.g / 0.02f, value.b / 0.02f, value.a);
		}
		target.SetColor(nameID, value);
		if (target.HasProperty(nameID2))
		{
			target.SetTexture(nameID2, texture ?? SolidTextures.White);
		}
		if (target.HasProperty(EnableEmissive))
		{
			target.SetFloat(EnableEmissive, 1f);
		}
		target.EnableKeyword(flag2 ? "_EMISSION" : "ENABLE_SELF_ILLUM");
	}
}
