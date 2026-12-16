using System;
using System.Collections.Generic;
using System.IO;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public sealed class BundleHandle
{
	private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");

	private static readonly int EnableEmissive = Shader.PropertyToID("_EnableEmissive");

	private readonly ModelProfile? _profile;

	private readonly Dictionary<string, ModelHandle> _models = new Dictionary<string, ModelHandle>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<string, ModelProfile.Prefab> _dressing = new Dictionary<string, ModelProfile.Prefab>(StringComparer.Ordinal);

	private readonly Dictionary<string, Material> _surfaces = new Dictionary<string, Material>(StringComparer.Ordinal);

	private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

	private readonly HashSet<string> _textureNames = new HashSet<string>(StringComparer.Ordinal);

	private bool _shaderReady;

	public string ModId { get; }

	public string Pack { get; }

	public AssetBundle Bundle { get; }

	public string Source { get; }

	internal string? Failure { get; }

	internal IEnumerable<ModelHandle> AllModels => _models.Values;

	internal BundleHandle(string modId, string pack, AssetBundle bundle, string source, ModelProfile? profile)
	{
		ModId = modId;
		Pack = pack;
		Bundle = bundle;
		Source = source;
		_profile = profile;
		if (profile != null)
		{
			foreach (ModelProfile.Prefab prefab in profile.Prefabs)
			{
				if (!bundle.Contains(prefab.name))
				{
					Failure = "the profile lists the prefab " + prefab.name + " but the bundle has none";
					return;
				}
				_models.Add(prefab.name, new ModelHandle(this, VisualNames.Join(pack, prefab.name), prefab.name));
				_dressing.Add(prefab.name, prefab);
			}
			{
				foreach (string texture in profile.Textures)
				{
					_textureNames.Add(texture);
				}
				return;
			}
		}
		foreach (string allAssetName in bundle.GetAllAssetNames())
		{
			string extension = Path.GetExtension(allAssetName);
			if (extension.Length == 0 || extension.Equals(".prefab", StringComparison.OrdinalIgnoreCase))
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(allAssetName);
				if (VisualNames.CheckItem(fileNameWithoutExtension) == null && !_models.ContainsKey(fileNameWithoutExtension))
				{
					_models.Add(fileNameWithoutExtension, new ModelHandle(this, VisualNames.Join(pack, fileNameWithoutExtension), allAssetName));
				}
			}
		}
	}

	public T? Get<T>(string name) where T : UnityEngine.Object
	{
		return Assets.Get<T>(ModId, Bundle, name);
	}

	public bool TryModel(string prefab, out ModelHandle model)
	{
		return _models.TryGetValue(prefab, out model);
	}

	public bool TryTexture(string name, out Texture2D texture)
	{
		if (_profile == null)
		{
			texture = (Bundle.Contains(name) ? Get<Texture2D>(name) : null);
			return texture != null;
		}
		if (_textures.TryGetValue(name, out texture))
		{
			return true;
		}
		if (_textureNames.Contains(name))
		{
			Texture2D texture2D = Get<Texture2D>(name);
			if ((object)texture2D != null)
			{
				_textures[name] = (texture = texture2D);
				return true;
			}
		}
		return false;
	}

	public bool Prepare()
	{
		if (_shaderReady || _profile == null)
		{
			return true;
		}
		if (Shaders.Find("Cell/Player/CustomGearShader") != null)
		{
			return _shaderReady = true;
		}
		Log.For(ModId).ErrorOnce("visual-pack-games-gear-shader-not-loaded", "ForgeVisual pack " + Pack + ": the game's gear shader is not loaded yet; its models show once a level has been built.");
		return false;
	}

	internal void Dress(string item, GameObject prefab)
	{
		if (!_dressing.TryGetValue(item, out ModelProfile.Prefab value))
		{
			return;
		}
		ModelProfile.RendererEntry[] renderers = value.renderers;
		foreach (ModelProfile.RendererEntry rendererEntry in renderers)
		{
			Renderer renderer = prefab.transform.Find(rendererEntry.name)?.GetComponent<Renderer>() ?? throw new InvalidDataException("the prefab " + value.name + " has no renderer " + rendererEntry.name);
			Material[] array = new Material[rendererEntry.surfaces.Length];
			for (int j = 0; j < array.Length; j++)
			{
				array[j] = Surface(rendererEntry.surfaces[j]);
			}
			renderer.sharedMaterials = new Il2CppReferenceArray<Material>(array);
		}
	}

	internal bool Lists(string item, Func<string, bool> path)
	{
		if (!_dressing.TryGetValue(item, out ModelProfile.Prefab value))
		{
			return false;
		}
		ModelProfile.RendererEntry[] renderers = value.renderers;
		foreach (ModelProfile.RendererEntry rendererEntry in renderers)
		{
			if (path(rendererEntry.name))
			{
				return true;
			}
		}
		string[] anchors = value.anchors;
		foreach (string arg in anchors)
		{
			if (path(arg))
			{
				return true;
			}
		}
		return false;
	}

	private Material Surface(string key)
	{
		if (_surfaces.TryGetValue(key, out Material value))
		{
			return value;
		}
		ModelProfile.Surface surface = null;
		foreach (ModelProfile.Surface surface2 in _profile.Surfaces)
		{
			if (surface2.key == key)
			{
				surface = surface2;
				break;
			}
		}
		if (surface == null)
		{
			throw new InvalidDataException("the profile has no surface " + key);
		}
		string why;
		Material material = Assets.Keep(LitMaterial.Create(Pack + " " + surface.key, Require<Texture2D>(surface.albedo), Require<Texture2D>(surface.metallic), cutout: false, 0f, out why) ?? throw new InvalidOperationException(why));
		if (surface.normal.Length != 0)
		{
			material.SetTexture(BumpMap, Require<Texture2D>(surface.normal));
		}
		if (surface.Emissive)
		{
			Glow.Write(material, new Color(surface.emissionColor[0], surface.emissionColor[1], surface.emissionColor[2], 1f), Require<Texture2D>(surface.emission));
		}
		else
		{
			material.SetFloat(EnableEmissive, 0f);
		}
		return _surfaces[key] = material;
	}

	private T Require<T>(string name) where T : UnityEngine.Object
	{
		return Assets.Keep(Get<T>(name) ?? throw new InvalidDataException("the bundle has no " + typeof(T).Name + " " + name));
	}
}
