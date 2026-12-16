using System;
using System.Collections.Generic;
using ForgeCore;
using GameData;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeUI;

public static class ItemModelIcons
{
	private const int Width = 496;

	private const int Height = 160;

	private const int Samples = 4;

	private const int Layer = 31;

	private const float Margin = 1.1f;

	private static readonly Vector3 Stage = new Vector3(4000f, 4000f, 4000f);

	private static readonly System.Collections.Generic.Dictionary<uint, Sprite?> Made = new System.Collections.Generic.Dictionary<uint, Sprite>();

	private static readonly System.Collections.Generic.Dictionary<uint, float> Waits = new System.Collections.Generic.Dictionary<uint, float>();

	private const float ModelWaitSeconds = 10f;

	private static Shader? _standard;

	private static readonly int[] StandInMaps = new int[3]
	{
		Shader.PropertyToID("_MainTex"),
		Shader.PropertyToID("_BumpMap"),
		Shader.PropertyToID("_MetallicGlossMap")
	};

	public static Sprite? Of(Item? item)
	{
		if (item == null || item.WasCollected)
		{
			return null;
		}
		ItemDataBlock itemDataBlock = item.ItemDataBlock;
		if (itemDataBlock == null)
		{
			return null;
		}
		uint persistentID = itemDataBlock.persistentID;
		if (Made.TryGetValue(persistentID, out Sprite value) && (value == null || value.texture != null))
		{
			return value;
		}
		string text = itemDataBlock.publicName ?? itemDataBlock.name ?? persistentID.ToString();
		if (!HasModel(item))
		{
			if (!Waits.TryGetValue(persistentID, out var value2))
			{
				value2 = (Waits[persistentID] = Time.unscaledTime);
			}
			if (Time.unscaledTime - value2 < 10f)
			{
				return null;
			}
			Waits.Remove(persistentID);
			return Of(itemDataBlock);
		}
		Sprite sprite;
		try
		{
			sprite = Build(item, text);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-item-model-icon", "Item model icon of '" + text + "' could not be rendered and is not drawn: " + ex?.ToString() + " (" + Renderers(item) + ")");
			sprite = null;
		}
		Waits.Remove(persistentID);
		Made[persistentID] = sprite;
		return sprite;
	}

	public static bool Waiting(Item? item)
	{
		if (item == null || item.WasCollected || item.ItemDataBlock == null)
		{
			return false;
		}
		if (!Made.ContainsKey(item.ItemDataBlock.persistentID))
		{
			return !HasModel(item);
		}
		return false;
	}

	private static bool HasModel(Item item)
	{
		if (!HasRenderers((item.m_itemModelHolder != null) ? item.m_itemModelHolder : item.transform))
		{
			if (item.BaseModel != null)
			{
				return item.BaseModel.Prefab != null;
			}
			return false;
		}
		return true;
	}

	private static bool HasRenderers(Transform root)
	{
		foreach (Renderer componentsInChild in root.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (componentsInChild != null)
			{
				return true;
			}
		}
		return false;
	}

	private static string Renderers(Item item)
	{
		try
		{
			Transform transform = ((item.m_itemModelHolder != null) ? item.m_itemModelHolder : item.transform);
			SortedDictionary<string, int[]> sortedDictionary = new SortedDictionary<string, int[]>(StringComparer.Ordinal);
			foreach (Renderer componentsInChild in transform.GetComponentsInChildren<Renderer>(includeInactive: true))
			{
				if (componentsInChild == null)
				{
					continue;
				}
				SkinnedMeshRenderer skinnedMeshRenderer = componentsInChild.TryCast<SkinnedMeshRenderer>();
				string key = ((skinnedMeshRenderer != null) ? "SkinnedMeshRenderer" : ((componentsInChild.TryCast<MeshRenderer>() != null) ? "MeshRenderer" : "other"));
				if (!sortedDictionary.TryGetValue(key, out var value))
				{
					value = (sortedDictionary[key] = new int[3]);
				}
				value[0]++;
				if (componentsInChild.enabled)
				{
					value[1]++;
				}
				MeshFilter component = componentsInChild.GetComponent<MeshFilter>();
				bool num;
				if (!(skinnedMeshRenderer != null))
				{
					if (!(component != null))
					{
						continue;
					}
					num = component.sharedMesh != null;
				}
				else
				{
					num = skinnedMeshRenderer.sharedMesh != null;
				}
				if (num)
				{
					value[2]++;
				}
			}
			System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
			foreach (System.Collections.Generic.KeyValuePair<string, int[]> item2 in sortedDictionary)
			{
				list.Add(item2.Key + " total " + item2.Value[0] + " enabled " + item2.Value[1] + " with mesh " + item2.Value[2]);
			}
			return "holder " + ((item.m_itemModelHolder != null) ? "model" : "item") + ", children " + transform.childCount + ", renderers " + ((list.Count == 0) ? "none" : string.Join(", ", list));
		}
		catch (Exception ex)
		{
			return "renderers unreadable: " + ex.GetType().Name;
		}
	}

	public static Sprite? Of(ItemDataBlock? block)
	{
		if (block == null)
		{
			return null;
		}
		uint persistentID = block.persistentID;
		if (Made.TryGetValue(persistentID, out Sprite value) && (value == null || value.texture != null))
		{
			return value;
		}
		string text = block.publicName ?? block.name ?? persistentID.ToString();
		System.Collections.Generic.List<GameObject> list = new System.Collections.Generic.List<GameObject>();
		if (ItemSpawnManager.ItemHasMode(persistentID, ItemMode.Pickup))
		{
			Il2CppSystem.Collections.Generic.List<GameObject> itemPrefabs = ItemSpawnManager.GetItemPrefabs(persistentID, ItemMode.Pickup);
			if (itemPrefabs != null)
			{
				Il2CppSystem.Collections.Generic.List<GameObject>.Enumerator enumerator = itemPrefabs.GetEnumerator();
				while (enumerator.MoveNext())
				{
					GameObject current = enumerator.Current;
					if (current != null)
					{
						list.Add(current);
					}
				}
			}
		}
		if (list.Count == 0)
		{
			if (!Waits.TryGetValue(persistentID, out var value2))
			{
				value2 = (Waits[persistentID] = Time.unscaledTime);
			}
			if (Time.unscaledTime - value2 < 10f)
			{
				return null;
			}
		}
		Sprite sprite;
		try
		{
			if (list.Count == 0)
			{
				throw new InvalidOperationException("the game has no pickup model of this item type");
			}
			sprite = FromPrefabs(list, text);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-item-model-icon", "Item model icon of '" + text + "' could not be rendered and is not drawn: " + ex);
			sprite = null;
		}
		Waits.Remove(persistentID);
		Made[persistentID] = sprite;
		return sprite;
	}

	private static Sprite Build(Item item, string name)
	{
		Transform root = ((item.m_itemModelHolder != null) ? item.m_itemModelHolder : item.transform);
		if (!HasRenderers(root) && item.BaseModel != null && item.BaseModel.Prefab != null)
		{
			return FromPrefabs(new System.Collections.Generic.List<GameObject> { item.BaseModel.Prefab }, name);
		}
		return FromModel(root, name);
	}

	private static Sprite FromPrefabs(System.Collections.Generic.List<GameObject> prefabs, string name)
	{
		GameObject gameObject = new GameObject("ForgeUI item icon hold")
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		gameObject.SetActive(value: false);
		try
		{
			GameObject gameObject2 = new GameObject("ForgeUI item icon model " + name);
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			foreach (GameObject prefab in prefabs)
			{
				UnityEngine.Object.Instantiate(prefab, gameObject2.transform);
			}
			return FromModel(gameObject2.transform, name);
		}
		finally
		{
			UnityEngine.Object.DestroyImmediate(gameObject);
		}
	}

	private static Sprite FromModel(Transform root, string name)
	{
		GameObject gameObject = new GameObject("ForgeUI item icon stage")
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		try
		{
			gameObject.transform.position = Stage;
			Matrix4x4 worldToLocalMatrix = root.worldToLocalMatrix;
			Bounds bounds = default(Bounds);
			int num = 0;
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			foreach (MeshRenderer componentsInChild in root.GetComponentsInChildren<MeshRenderer>(includeInactive: true))
			{
				if (componentsInChild == null || !componentsInChild.enabled)
				{
					continue;
				}
				if (componentsInChild.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
				{
					num2++;
					continue;
				}
				if (!ActiveUnder(componentsInChild.transform, root))
				{
					num3++;
					continue;
				}
				MeshFilter component = componentsInChild.GetComponent<MeshFilter>();
				Mesh mesh = ((component != null) ? component.sharedMesh : null);
				if (mesh == null || componentsInChild.sharedMaterial == null)
				{
					num4++;
					continue;
				}
				GameObject obj = new GameObject("part")
				{
					layer = 31,
					hideFlags = HideFlags.HideAndDontSave
				};
				Matrix4x4 matrix4x = worldToLocalMatrix * componentsInChild.transform.localToWorldMatrix;
				Transform transform = obj.transform;
				transform.SetParent(gameObject.transform, worldPositionStays: false);
				transform.localPosition = matrix4x.GetColumn(3);
				transform.localRotation = matrix4x.rotation;
				transform.localScale = matrix4x.lossyScale;
				obj.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
				meshRenderer.sharedMaterials = componentsInChild.sharedMaterials;
				meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer.receiveShadows = false;
				if (num++ == 0)
				{
					bounds = meshRenderer.bounds;
				}
				else
				{
					bounds.Encapsulate(meshRenderer.bounds);
				}
			}
			if (num == 0)
			{
				throw new InvalidOperationException("the item's model has no visible mesh (shadow-only " + num2 + ", switched off " + num3 + ", no mesh or material " + num4 + ")");
			}
			System.Collections.Generic.List<Material> list = StandIns(gameObject);
			try
			{
				return Photograph(gameObject, bounds, name) ?? throw new InvalidOperationException("the camera drew nothing of the item's model (an empty picture)");
			}
			finally
			{
				foreach (Material item in list)
				{
					UnityEngine.Object.DestroyImmediate(item);
				}
			}
		}
		finally
		{
			UnityEngine.Object.DestroyImmediate(gameObject);
		}
	}

	private static System.Collections.Generic.List<Material> StandIns(GameObject stage)
	{
		if (_standard == null)
		{
			_standard = Shader.Find("Standard");
		}
		if (_standard == null)
		{
			throw new InvalidOperationException("Unity's standard shader is not loaded to draw the item's model with");
		}
		System.Collections.Generic.Dictionary<IntPtr, Material> dictionary = new System.Collections.Generic.Dictionary<IntPtr, Material>();
		foreach (MeshRenderer componentsInChild in stage.GetComponentsInChildren<MeshRenderer>(includeInactive: true))
		{
			Il2CppReferenceArray<Material> sharedMaterials = componentsInChild.sharedMaterials;
			for (int i = 0; i < sharedMaterials.Length; i++)
			{
				Material material = sharedMaterials[i];
				if (material == null)
				{
					continue;
				}
				if (!dictionary.TryGetValue(material.Pointer, out var value))
				{
					value = new Material(_standard)
					{
						name = "ForgeUI item icon stand-in " + material.name,
						hideFlags = HideFlags.HideAndDontSave
					};
					int[] standInMaps = StandInMaps;
					foreach (int nameID in standInMaps)
					{
						if (material.HasProperty(nameID))
						{
							value.SetTexture(nameID, material.GetTexture(nameID));
						}
					}
					dictionary[material.Pointer] = value;
				}
				sharedMaterials[i] = value;
			}
			componentsInChild.sharedMaterials = sharedMaterials;
		}
		return new System.Collections.Generic.List<Material>(dictionary.Values);
	}

	private static bool ActiveUnder(Transform t, Transform holder)
	{
		Transform transform = t;
		while (transform != null && transform != holder)
		{
			if (!transform.gameObject.activeSelf)
			{
				return false;
			}
			transform = transform.parent;
		}
		return true;
	}

	private static Sprite? Photograph(GameObject stage, Bounds bounds, string name)
	{
		GameObject gameObject = new GameObject("ForgeUI item icon rig")
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		RenderTexture renderTexture = null;
		RenderTexture active = RenderTexture.active;
		try
		{
			int num = int.MinValue;
			GameObject gameObject2 = new GameObject("key")
			{
				layer = 31
			};
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			Light light = gameObject2.AddComponent<Light>();
			light.type = LightType.Directional;
			light.shadows = LightShadows.None;
			light.cullingMask = num;
			light.intensity = 1.1f;
			GameObject gameObject3 = new GameObject("fill")
			{
				layer = 31
			};
			gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
			Light light2 = gameObject3.AddComponent<Light>();
			light2.type = LightType.Directional;
			light2.shadows = LightShadows.None;
			light2.cullingMask = num;
			light2.intensity = 0.45f;
			Vector3 e = bounds.extents;
			Vector3[] array = new Vector3[3]
			{
				Vector3.right,
				Vector3.up,
				Vector3.forward
			};
			int[] array2 = new int[3] { 0, 1, 2 };
			Array.Sort(array2, (int a, int b) => e[a].CompareTo(e[b]));
			Vector3 vector = array[array2[0]];
			Vector3 vector2 = array[array2[1]];
			Vector3 vector3 = array[array2[2]];
			Vector3 normalized = (vector + vector2 * 0.45f - vector3 * 0.35f).normalized;
			Vector3 center = bounds.center;
			Transform transform = gameObject.transform;
			transform.position = center + normalized * 20f;
			transform.rotation = Quaternion.LookRotation(-normalized, vector2);
			gameObject2.transform.rotation = Quaternion.LookRotation(transform.forward + transform.up * -0.5f + transform.right * 0.6f, transform.up);
			gameObject3.transform.rotation = Quaternion.LookRotation(transform.forward + transform.up * 0.2f - transform.right * 0.8f, transform.up);
			float num2 = 0f;
			float val = 0f;
			for (int i = 0; i < 8; i++)
			{
				Vector3 lhs = bounds.min + Vector3.Scale(bounds.size, new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1)) - center;
				num2 = Math.Max(num2, Math.Abs(Vector3.Dot(lhs, transform.right)));
				val = Math.Max(val, Math.Abs(Vector3.Dot(lhs, transform.up)));
			}
			float size = Math.Max(val, num2 * 160f / 496f) * 1.1f;
			renderTexture = RenderTexture.GetTemporary(496, 160, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
			Color32[] array3 = Shot(transform, size, num, renderTexture, Color.black);
			Color32[] array4 = Shot(transform, size, num, renderTexture, Color.white);
			Color32[] array5 = new Color32[array3.Length];
			int num3 = 0;
			for (int j = 0; j < array5.Length; j++)
			{
				Color32 color = array3[j];
				Color32 color2 = array4[j];
				float num4 = Math.Clamp(1f - (float)(color2.r - color.r + (color2.g - color.g) + (color2.b - color.b)) / 765f, 0f, 1f);
				if (!(num4 < 0.02f))
				{
					num3++;
					array5[j] = new Color32(Channel(color.r, num4), Channel(color.g, num4), Channel(color.b, num4), (byte)Math.Round(num4 * 255f));
				}
			}
			if (num3 == 0)
			{
				return null;
			}
			Texture2D texture2D = new Texture2D(496, 160, TextureFormat.RGBA32, mipChain: false)
			{
				name = "ForgeUI item " + name,
				hideFlags = HideFlags.HideAndDontSave
			};
			Il2CppArrays.Upload(texture2D, array5);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, 496f, 160f), new Vector2(0.5f, 0.5f), 100f);
			sprite.name = texture2D.name;
			sprite.hideFlags = HideFlags.HideAndDontSave;
			return sprite;
		}
		finally
		{
			RenderTexture.active = active;
			if (renderTexture != null)
			{
				RenderTexture.ReleaseTemporary(renderTexture);
			}
			UnityEngine.Object.DestroyImmediate(gameObject);
		}
	}

	private static byte Channel(byte value, float coverage)
	{
		return (byte)Math.Min(255.0, Math.Round((float)(int)value / coverage));
	}

	private static Color32[] Shot(Transform view, float size, int mask, RenderTexture target, Color background)
	{
		Transform view2 = view;
		OffscreenCamera.Render(target, delegate(Camera cam)
		{
			cam.cullingMask = mask;
			cam.orthographic = true;
			cam.orthographicSize = size;
			cam.nearClipPlane = 0.01f;
			cam.farClipPlane = 100f;
			cam.backgroundColor = background;
			cam.transform.SetPositionAndRotation(view2.position, view2.rotation);
		});
		RenderTexture.active = target;
		Texture2D texture2D = new Texture2D(496, 160, TextureFormat.RGBA32, mipChain: false)
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		try
		{
			texture2D.ReadPixels(new Rect(0f, 0f, 496f, 160f), 0, 0, recalculateMipMaps: false);
			return Il2CppArrays.ToManaged(texture2D.GetPixels32());
		}
		finally
		{
			UnityEngine.Object.DestroyImmediate(texture2D);
		}
	}
}
