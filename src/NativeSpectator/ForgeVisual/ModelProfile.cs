using System;
using System.Collections.Generic;
using System.Text.Json;

namespace ForgeVisual;

internal sealed class ModelProfile
{
	internal sealed class Surface
	{
		public string key { get; set; } = "";

		public string albedo { get; set; } = "";

		public string metallic { get; set; } = "";

		public string normal { get; set; } = "";

		public string emission { get; set; } = "";

		public float[] emissionColor { get; set; } = Array.Empty<float>();

		internal bool Emissive
		{
			get
			{
				if (emission.Length != 0)
				{
					return emissionColor.Length == 3;
				}
				return false;
			}
		}
	}

	internal sealed class RendererEntry
	{
		public string name { get; set; } = "";

		public string[] surfaces { get; set; } = Array.Empty<string>();

	}

	internal sealed class Prefab
	{
		public string name { get; set; } = "";

		public RendererEntry[] renderers { get; set; } = Array.Empty<RendererEntry>();

		public string[] anchors { get; set; } = Array.Empty<string>();

	}

	private sealed class Document
	{
		public int format { get; set; }

		public Prefab[] prefabs { get; set; } = Array.Empty<Prefab>();

		public Surface[] surfaces { get; set; } = Array.Empty<Surface>();

		public string[] textures { get; set; } = Array.Empty<string>();

	}

	internal const string AssetName = "ordnance-profile";

	internal const int Format = 1;

	internal IReadOnlyList<Prefab> Prefabs { get; }

	internal IReadOnlyList<Surface> Surfaces { get; }

	internal IReadOnlyList<string> Textures { get; }

	private ModelProfile(Document d)
	{
		Prefabs = d.prefabs;
		Surfaces = d.surfaces;
		Textures = d.textures;
	}

	internal static ModelProfile? Read(string json, out string? why)
	{
		why = null;
		Document document;
		try
		{
			document = JsonSerializer.Deserialize<Document>(json);
		}
		catch (JsonException ex)
		{
			why = "the profile is not valid JSON: " + ex.Message;
			return null;
		}
		if (document == null)
		{
			why = "the profile is empty";
			return null;
		}
		if (document.format != 1)
		{
			why = "profile format " + document.format + " is not " + 1 + "; rebuild the bundle";
			return null;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		Surface[] surfaces = document.surfaces;
		foreach (Surface surface in surfaces)
		{
			if (surface == null || surface.key.Length == 0)
			{
				why = "a surface has no key";
				return null;
			}
			if (!hashSet.Add(surface.key))
			{
				why = "surface " + surface.key + " is listed twice";
				return null;
			}
			if (surface.albedo.Length == 0 || surface.metallic.Length == 0)
			{
				why = "surface " + surface.key + " lacks its albedo or metallic map";
				return null;
			}
		}
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
		Prefab[] prefabs = document.prefabs;
		string[] surfaces2;
		foreach (Prefab prefab in prefabs)
		{
			if (prefab == null || prefab.name.Length == 0)
			{
				why = "a prefab has no name";
				return null;
			}
			string text = VisualNames.CheckItem(prefab.name);
			if (text != null)
			{
				why = text;
				return null;
			}
			if (!hashSet2.Add(prefab.name))
			{
				why = "prefab " + prefab.name + " is listed twice";
				return null;
			}
			RendererEntry[] renderers = prefab.renderers;
			foreach (RendererEntry rendererEntry in renderers)
			{
				surfaces2 = rendererEntry.surfaces;
				foreach (string text2 in surfaces2)
				{
					if (!hashSet.Contains(text2))
					{
						why = "prefab " + prefab.name + " renderer " + rendererEntry.name + " names the unknown surface " + text2;
						return null;
					}
				}
			}
		}
		HashSet<string> hashSet3 = new HashSet<string>(StringComparer.Ordinal);
		surfaces2 = document.textures;
		foreach (string text3 in surfaces2)
		{
			string text4 = VisualNames.CheckItem(text3);
			if (text4 != null)
			{
				why = text4;
				return null;
			}
			if (!hashSet3.Add(text3))
			{
				why = "texture " + text3 + " is listed twice";
				return null;
			}
		}
		return new ModelProfile(document);
	}
}
