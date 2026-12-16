using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class ToonDress : IDisposable
{
	private readonly Renderer _renderer;

	private readonly Material[] _lit;

	private readonly bool[] _toon;

	private readonly IReadOnlyDictionary<string, float[]>?[] _parameters;

	private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

	private GameObject? _overlay;

	public ToonLighting? Lighting { get; private set; }

	public List<string> Unknown { get; } = new List<string>();

	private ToonDress(Renderer renderer, Material[] lit, bool[] toon, IReadOnlyDictionary<string, float[]>?[] parameters)
	{
		_renderer = renderer;
		_lit = lit;
		_toon = toon;
		_parameters = parameters;
	}

	public static ToonDress Wear(Renderer renderer, IReadOnlyList<bool> toon, IReadOnlyList<IReadOnlyDictionary<string, float[]>?>? parameters = null)
	{
		if (renderer == null || renderer.WasCollected)
		{
			throw new ArgumentNullException("renderer");
		}
		Il2CppReferenceArray<Material> sharedMaterials = renderer.sharedMaterials;
		Material[] array = new Material[sharedMaterials.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = sharedMaterials[i];
		}
		bool[] array2 = new bool[array.Length];
		IReadOnlyDictionary<string, float[]>[] array3 = new IReadOnlyDictionary<string, float[]>[array.Length];
		for (int j = 0; j < array.Length; j++)
		{
			array2[j] = j < toon.Count && toon[j] && array[j] != null;
			array3[j] = ((parameters != null && j < parameters.Count) ? parameters[j] : null);
		}
		return new ToonDress(renderer, array, array2, array3);
	}

	public bool Set(ToonLighting? lighting)
	{
		if (_renderer == null || _renderer.WasCollected)
		{
			return false;
		}
		Clear();
		Lighting = null;
		if (lighting.HasValue)
		{
			ToonLighting valueOrDefault = lighting.GetValueOrDefault();
			Material[] array = (Material[])_lit.Clone();
			Material[] array2 = ((valueOrDefault == ToonLighting.Deferred) ? new Material[_lit.Length] : null);
			Unknown.Clear();
			for (int i = 0; i < _lit.Length; i++)
			{
				if (!_toon[i])
				{
					if (array2 != null)
					{
						array2[i] = Toon.Nothing();
					}
					continue;
				}
				Material material = Toon.From(_lit[i], valueOrDefault);
				if (material == null)
				{
					return Missing((valueOrDefault == ToonLighting.Forward) ? "ForgeVisual/ToonForward" : "ForgeVisual/ToonDeferred");
				}
				_made.Add(material);
				Unknown.AddRange(Toon.Apply(material, _parameters[i]));
				array[i] = material;
				if (array2 != null)
				{
					Material material2 = Toon.Overlay(material);
					if (material2 == null)
					{
						return Missing("ForgeVisual/ToonOverlay");
					}
					_made.Add(material2);
					array2[i] = material2;
				}
			}
			if (array2 != null && Array.Exists(array2, (Material m) => m == null))
			{
				return Missing("ForgeVisual/LitCutout");
			}
			_renderer.sharedMaterials = array;
			if (array2 != null)
			{
				Overlay(array2);
			}
			Lighting = valueOrDefault;
			return true;
		}
		return true;
	}

	private bool Missing(string shader)
	{
		Clear();
		Plugin.Logger.ErrorOnce("visual-toon-shader-missing", "ForgeVisual's toon shader " + shader + " is not loaded; toon surfaces draw lit.");
		return false;
	}

	private void Overlay(Material[] materials)
	{
		_overlay = new GameObject("ForgeToon overlay")
		{
			layer = _renderer.gameObject.layer
		};
		_overlay.transform.SetParent(_renderer.transform, worldPositionStays: false);
		SkinnedMeshRenderer skinnedMeshRenderer = _renderer.TryCast<SkinnedMeshRenderer>();
		Renderer renderer;
		if (skinnedMeshRenderer != null)
		{
			SkinnedMeshRenderer skinnedMeshRenderer2 = _overlay.AddComponent<SkinnedMeshRenderer>();
			skinnedMeshRenderer2.sharedMesh = skinnedMeshRenderer.sharedMesh;
			skinnedMeshRenderer2.bones = skinnedMeshRenderer.bones;
			skinnedMeshRenderer2.rootBone = skinnedMeshRenderer.rootBone;
			skinnedMeshRenderer2.localBounds = skinnedMeshRenderer.localBounds;
			renderer = skinnedMeshRenderer2;
		}
		else
		{
			_overlay.AddComponent<MeshFilter>().sharedMesh = _renderer.GetComponent<MeshFilter>().sharedMesh;
			renderer = _overlay.AddComponent<MeshRenderer>();
		}
		renderer.shadowCastingMode = ((_renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly) ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off);
		renderer.receiveShadows = false;
		renderer.sharedMaterials = materials;
		OwnBodyCut.Made(_renderer, renderer);
	}

	private void Clear()
	{
		if (_renderer != null && !_renderer.WasCollected)
		{
			_renderer.sharedMaterials = _lit;
		}
		if (_overlay != null && !_overlay.WasCollected)
		{
			UnityEngine.Object.Destroy(_overlay);
		}
		_overlay = null;
		foreach (UnityEngine.Object item in _made)
		{
			if (item != null && !item.WasCollected)
			{
				UnityEngine.Object.Destroy(item);
			}
		}
		_made.Clear();
	}

	public void Dispose()
	{
		Clear();
		Lighting = null;
	}
}
