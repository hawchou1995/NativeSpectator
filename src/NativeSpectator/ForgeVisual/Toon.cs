using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public static class Toon
{
	private static readonly int MainTex = Shader.PropertyToID("_MainTex");

	private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");

	private static readonly int UseNormalMap = Shader.PropertyToID("_UseNormalMap");

	private static readonly int Cutoff = Shader.PropertyToID("_Cutoff");

	private static readonly int MetallicGlossMap = Shader.PropertyToID("_MetallicGlossMap");

	private static readonly int OutlineNormals = Shader.PropertyToID("_OutlineNormals");

	private const string AlphaTest = "_ALPHATEST_ON";

	private static Material? _nothing;

	public static Material? Create(ToonLighting lighting, string name)
	{
		Shader shader = ((lighting == ToonLighting.Forward) ? Shaders.ToonForward : Shaders.ToonDeferred);
		if (!(shader == null))
		{
			return new Material(shader)
			{
				name = name
			};
		}
		return null;
	}

	public static Material? From(Material lit, ToonLighting lighting)
	{
		Material material = Create(lighting, lit.name + " (toon)");
		if (material == null)
		{
			return null;
		}
		if (lit.HasProperty(MainTex))
		{
			material.SetTexture(MainTex, lit.GetTexture(MainTex));
		}
		Texture texture = (lit.HasProperty(BumpMap) ? lit.GetTexture(BumpMap) : null);
		if (texture != null)
		{
			material.SetTexture(BumpMap, texture);
			material.SetFloat(UseNormalMap, 1f);
		}
		Texture texture2 = (lit.HasProperty(MetallicGlossMap) ? lit.GetTexture(MetallicGlossMap) : null);
		if (texture2 != null)
		{
			material.SetTexture(MetallicGlossMap, texture2);
		}
		if (lit.HasProperty(OutlineNormals))
		{
			material.SetFloat(OutlineNormals, lit.GetFloat(OutlineNormals));
		}
		Glow.Preserve(lit, material);
		if (LitMaterial.IsFirstPerson(lit))
		{
			LitMaterial.SetFirstPerson(material, on: true);
		}
		if (lit.HasProperty(Cutoff))
		{
			material.SetFloat(Cutoff, lit.GetFloat(Cutoff));
			material.EnableKeyword("_ALPHATEST_ON");
			material.renderQueue = 2450;
		}
		return material;
	}

	public static List<string> Apply(Material toon, IReadOnlyDictionary<string, float[]>? parameters)
	{
		List<string> list = new List<string>();
		if (parameters == null)
		{
			return list;
		}
		foreach (KeyValuePair<string, float[]> parameter in parameters)
		{
			parameter.Deconstruct(out var key, out var value);
			string text = key;
			float[] array = value;
			object obj;
			if (text.Length != 0)
			{
				string text2 = char.ToUpperInvariant(text[0]).ToString();
				key = text;
				obj = "_" + text2 + key.Substring(1, key.Length - 1);
			}
			else
			{
				obj = "";
			}
			string text3 = (string)obj;
			if (text3.Length == 0 || !toon.HasProperty(text3))
			{
				list.Add(text);
				continue;
			}
			if (array.Length == 1)
			{
				toon.SetFloat(text3, array[0]);
				continue;
			}
			int num = array.Length;
			if ((uint)(num - 3) <= 1u)
			{
				toon.SetColor(text3, new Color(array[0], array[1], array[2], (array.Length == 4) ? array[3] : 1f));
			}
			else
			{
				list.Add(text);
			}
		}
		return list;
	}

	public static Material? Overlay(Material deferred)
	{
		Shader toonOverlay = Shaders.ToonOverlay;
		if (toonOverlay == null)
		{
			return null;
		}
		Material material = new Material(toonOverlay);
		material.name = deferred.name + " (toon overlay)";
		material.CopyPropertiesFromMaterial(deferred);
		material.shaderKeywords = deferred.shaderKeywords;
		return material;
	}

	internal static Material? Nothing()
	{
		if (_nothing != null && !_nothing.WasCollected)
		{
			return _nothing;
		}
		Shader litCutout = Shaders.LitCutout;
		if (litCutout == null)
		{
			return null;
		}
		_nothing = new Material(litCutout)
		{
			name = "ForgeVisual toon overlay (no toon)",
			hideFlags = HideFlags.HideAndDontSave
		};
		_nothing.SetFloat(Cutoff, 2f);
		return _nothing;
	}
}
