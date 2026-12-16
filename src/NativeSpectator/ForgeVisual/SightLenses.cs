using System;
using System.Collections.Generic;
using ForgeCore;
using GameData;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public static class SightLenses
{
	public const string Holographic = "Unlit/HolographicSight_3Layers";

	public const string Thermal = "Unlit/HolographicSight_Thermal";

	public const float LensThickness = 0.02f;

	private static readonly Dictionary<string, SightLensTemplate> Templates = new Dictionary<string, SightLensTemplate>(StringComparer.Ordinal);

	private static Mesh? _pane;

	public static SightLensTemplate Of(uint sightPart)
	{
		string key = "part:" + sightPart;
		if (Templates.TryGetValue(key, out SightLensTemplate value))
		{
			return Advance(value);
		}
		GearPartGeneralData gearPartGeneralData = GameDataBlockBase<GearSightPartDataBlock>.GetBlock(sightPart)?.General;
		SightLensTemplate sightLensTemplate = ((gearPartGeneralData == null || string.IsNullOrEmpty(gearPartGeneralData.Model)) ? new SightLensTemplate(key, "", AssetBundleName.None, AssetBundleShard.S1, null, "Unlit/HolographicSight_3Layers") : new SightLensTemplate(key, gearPartGeneralData.Model, gearPartGeneralData.AssetBundle, gearPartGeneralData.BundleShard, null, "Unlit/HolographicSight_3Layers"));
		Templates[key] = sightLensTemplate;
		if (sightLensTemplate.Prefab.Length == 0)
		{
			return Fail(sightLensTemplate, "the game has no sight part " + sightPart);
		}
		return Advance(sightLensTemplate);
	}

	public static SightLensTemplate Of(string prefab, AssetBundleName bundle, AssetBundleShard shard, string node, string shader)
	{
		string key = prefab + "|" + node + "|" + shader;
		if (!Templates.TryGetValue(key, out SightLensTemplate value))
		{
			value = (Templates[key] = new SightLensTemplate(key, prefab, bundle, shard, node, shader));
		}
		return Advance(value);
	}

	public static Material Copy(SightLensTemplate template, string name)
	{
		if (template.State != SightLensState.Ready || template.Material == null)
		{
			throw new InvalidOperationException("The sight lens " + template.Key + " is not ready.");
		}
		return new Material(template.Material)
		{
			name = name
		};
	}

	public static bool IsLens(Renderer renderer)
	{
		string text = ((renderer.sharedMaterial == null || renderer.sharedMaterial.shader == null) ? null : renderer.sharedMaterial.shader.name);
		if ((text == "Unlit/HolographicSight_3Layers" || text == "Unlit/HolographicSight_Thermal") ? true : false)
		{
			return IsFlat(renderer);
		}
		return false;
	}

	public static bool IsFlat(Renderer renderer)
	{
		MeshFilter component = renderer.GetComponent<MeshFilter>();
		Mesh mesh = ((component == null) ? null : component.sharedMesh);
		if (mesh == null)
		{
			return false;
		}
		Vector3 size = mesh.bounds.size;
		return Mathf.Min(size.x, Mathf.Min(size.y, size.z)) <= 0.02f;
	}

	public static MeshRenderer Duplicate(MeshRenderer glass, Material lens, string name)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(glass.gameObject, glass.transform.parent, worldPositionStays: false);
		gameObject.name = name;
		MeshRenderer component = gameObject.GetComponent<MeshRenderer>();
		component.sharedMaterial = lens;
		lens.renderQueue = glass.sharedMaterial.renderQueue - 1;
		MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
		glass.GetPropertyBlock(materialPropertyBlock);
		component.SetPropertyBlock(materialPropertyBlock);
		return component;
	}

	public static MeshRenderer Pane(Transform parent, Vector3 position, Quaternion rotation, Vector2 size, Material lens, string name)
	{
		if (!(size.x > 0f) || !(size.y > 0f) || float.IsInfinity(size.x) || float.IsInfinity(size.y))
		{
			throw new ArgumentOutOfRangeException("size", "A lens pane needs a positive, finite size.");
		}
		GameObject obj = new GameObject(name)
		{
			layer = parent.gameObject.layer
		};
		Transform transform = obj.transform;
		transform.SetParent(parent, worldPositionStays: false);
		transform.localPosition = position;
		transform.localRotation = rotation;
		transform.localScale = new Vector3(size.x, size.y, 1f);
		obj.AddComponent<MeshFilter>().sharedMesh = PaneMesh();
		MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = lens;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		return meshRenderer;
	}

	private static Mesh PaneMesh()
	{
		if (_pane != null)
		{
			return _pane;
		}
		Mesh mesh = MeshArrays.Build("ForgeVisual sight lens", new float[12]
		{
			-0.5f, -0.5f, 0f, -0.5f, 0.5f, 0f, 0.5f, 0.5f, 0f, 0.5f,
			-0.5f, 0f
		}, new float[12]
		{
			0f, 0f, -1f, 0f, 0f, -1f, 0f, 0f, -1f, 0f,
			0f, -1f
		}, new float[8] { 0f, 0f, 0f, 1f, 1f, 1f, 1f, 0f }, null, new int[6] { 0, 1, 2, 0, 2, 3 });
		mesh.UploadMeshData(markNoLongerReadable: true);
		mesh.hideFlags = HideFlags.HideAndDontSave;
		_pane = mesh;
		return mesh;
	}

	private static SightLensTemplate Fail(SightLensTemplate template, string why)
	{
		template.State = SightLensState.Failed;
		template.Failure = why;
		Plugin.Logger.ErrorOnce("visual-sight-lens-unavailable", why + "; no lens is drawn from it.");
		return template;
	}

	private static SightLensTemplate Advance(SightLensTemplate template)
	{
		SightLensTemplate template2 = template;
		if (template2.State != 0 || template2.InFlight)
		{
			return template2;
		}
		if (Take(template2))
		{
			return template2;
		}
		string shard = GameAssets.ShardName(template2.Bundle, template2.Shard);
		GameShardState gameShardState = GameAssets.ReadShard(shard);
		if (gameShardState.Registered)
		{
			return Fail(template2, "the shard " + shard + " is loaded without " + template2.Prefab);
		}
		if (gameShardState.HasCount && gameShardState.Count > 0)
		{
			return template2;
		}
		template2.InFlight = true;
		GameAssets.LoadShard(template2.Bundle, template2.Shard, delegate
		{
			template2.InFlight = false;
			if (!Take(template2))
			{
				Fail(template2, "the shard " + shard + " loaded without " + template2.Prefab);
			}
		});
		return template2;
	}

	private static bool Take(SightLensTemplate template)
	{
		GameObject gameObject = GameAssets.Get<GameObject>(template.Prefab);
		if (gameObject == null)
		{
			return false;
		}
		Renderer renderer = null;
		if (template.Node != null)
		{
			renderer = gameObject.transform.Find(template.Node)?.GetComponent<MeshRenderer>();
		}
		else
		{
			foreach (MeshRenderer componentsInChild in gameObject.GetComponentsInChildren<MeshRenderer>(includeInactive: true))
			{
				if (componentsInChild.sharedMaterial != null && componentsInChild.sharedMaterial.shader != null && componentsInChild.sharedMaterial.shader.name == template.Shader && IsFlat(componentsInChild))
				{
					renderer = componentsInChild;
					break;
				}
			}
		}
		Material material = ((renderer == null) ? null : renderer.sharedMaterial);
		if (material == null || material.shader == null || material.shader.name != template.Shader)
		{
			Fail(template, template.Prefab + ((template.Node != null) ? ("/" + template.Node) : "") + " has no flat lens drawn with " + template.Shader);
			return true;
		}
		template.Material = new Material(material)
		{
			name = "ForgeVisual lens " + material.name,
			hideFlags = HideFlags.HideAndDontSave
		};
		template.State = SightLensState.Ready;
		return true;
	}
}
