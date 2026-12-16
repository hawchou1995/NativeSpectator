using System;
using System.Globalization;
using System.Text;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;

namespace ForgeUI;

internal static class NativeUi
{
	private static MaterialPropertyBlock? _clipBlock;

	private static bool _glyphClipFailed;

	internal static void StripLocalization(GameObject root)
	{
		foreach (MonoBehaviour componentsInChild in root.GetComponentsInChildren<MonoBehaviour>(includeInactive: true))
		{
			if (!(componentsInChild == null) && componentsInChild.GetIl2CppType().Name.Contains("Localiz", StringComparison.Ordinal))
			{
				UnityEngine.Object.DestroyImmediate(componentsInChild);
			}
		}
	}

	internal static string Structure(GameObject go)
	{
		StringBuilder stringBuilder = new StringBuilder("components [");
		foreach (Component component2 in go.GetComponents<Component>())
		{
			stringBuilder.Append((component2 == null) ? "?" : component2.GetIl2CppType().Name).Append(' ');
		}
		MeshRenderer component = go.GetComponent<MeshRenderer>();
		stringBuilder.Append("], materials ").Append((component != null) ? component.sharedMaterials.Length : 0).Append(", children [");
		for (int i = 0; i < go.transform.childCount; i++)
		{
			GameObject gameObject = go.transform.GetChild(i).gameObject;
			stringBuilder.Append(gameObject.name).Append(" (");
			foreach (Component component3 in gameObject.GetComponents<Component>())
			{
				stringBuilder.Append((component3 == null) ? "?" : component3.GetIl2CppType().Name).Append(' ');
			}
			stringBuilder.Append(") ");
		}
		return stringBuilder.Append(']').ToString();
	}

	internal static void ClipFallbackGlyphs(UIClipFeeder? feeder)
	{
		if (_glyphClipFailed || feeder == null || feeder.WasCollected)
		{
			return;
		}
		try
		{
			Transform clippingScanRoot = feeder.m_clippingScanRoot;
			if (clippingScanRoot == null)
			{
				return;
			}
			if (_clipBlock == null)
			{
				_clipBlock = new MaterialPropertyBlock();
			}
			foreach (TMP_SubMesh componentsInChild in clippingScanRoot.GetComponentsInChildren<TMP_SubMesh>(includeInactive: true))
			{
				TMP_Text textComponent = componentsInChild.textComponent;
				Renderer renderer = componentsInChild.renderer;
				if (!(textComponent == null) && !(renderer == null))
				{
					Renderer component = textComponent.GetComponent<Renderer>();
					if (!(component == null))
					{
						component.GetPropertyBlock(_clipBlock);
						renderer.SetPropertyBlock(_clipBlock);
					}
				}
			}
		}
		catch (Exception ex)
		{
			_glyphClipFailed = true;
			Plugin.Error("ui-list-fallback-glyphs-not-clipped", "Fallback-font glyphs (Chinese, among others) of list texts could not be handed to the list's clipping; they may show past the list's edge: " + ex);
		}
	}

	internal static void SetText(TextMeshPro text, string value)
	{
		if (text.text != value)
		{
			text.SetText(value);
		}
	}

	internal static void SetActive(Component component, bool active)
	{
		if (component.gameObject.activeSelf != active)
		{
			component.gameObject.SetActive(active);
		}
	}

	internal static Sprite Build(string name, int width, int height, float pixelsPerUnit, Func<int, int, float> alpha)
	{
		Sprite sprite = Sprite.Create(BuildTexture(name, width, height, alpha), new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
		sprite.name = name;
		sprite.hideFlags = HideFlags.HideAndDontSave;
		return sprite;
	}

	internal static Texture2D BuildTexture(string name, int width, int height, Func<int, int, float> alpha)
	{
		Texture2D texture2D = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false)
		{
			name = name,
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		Color32[] array = new Color32[width * height];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				array[i * width + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Math.Round(Math.Clamp(alpha(j, i), 0f, 1f) * 255f));
			}
		}
		Il2CppArrays.Upload(texture2D, array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	internal static Sprite BuildTile(string name, int size, Func<int, int, float> alpha)
	{
		Texture2D texture2D = BuildTexture(name, size, size, alpha);
		texture2D.wrapMode = TextureWrapMode.Repeat;
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0u, SpriteMeshType.FullRect);
		sprite.name = name;
		sprite.hideFlags = HideFlags.HideAndDontSave;
		return sprite;
	}

	internal static Sprite BuildSliced(string name, int size, float pixelsPerUnit, Vector4 border, Func<float, float, float> alpha)
	{
		Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
		{
			name = name,
			filterMode = FilterMode.Bilinear,
			wrapMode = TextureWrapMode.Clamp,
			hideFlags = HideFlags.HideAndDontSave
		};
		Color32[] array = new Color32[size * size];
		for (int i = 0; i < size; i++)
		{
			for (int j = 0; j < size; j++)
			{
				array[i * size + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Math.Round(Math.Clamp(alpha((float)j + 0.5f, (float)i + 0.5f), 0f, 1f) * 255f));
			}
		}
		Il2CppArrays.Upload(texture2D, array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0u, SpriteMeshType.FullRect, border);
		sprite.name = name;
		sprite.hideFlags = HideFlags.HideAndDontSave;
		return sprite;
	}

	internal static float Triangle(Vector2 p, Vector2[] t)
	{
		float num = float.MaxValue;
		int num2 = Math.Sign((t[1].x - t[0].x) * (t[2].y - t[0].y) - (t[1].y - t[0].y) * (t[2].x - t[0].x));
		for (int i = 0; i < 3; i++)
		{
			Vector2 vector = t[i];
			Vector2 vector2 = t[(i + 1) % 3] - vector;
			float val = (float)num2 * (vector2.x * (p.y - vector.y) - vector2.y * (p.x - vector.x)) / vector2.magnitude;
			num = Math.Min(num, val);
		}
		return num;
	}

	internal static Camera? CameraFor(Transform t)
	{
		Transform transform = t;
		while (transform != null)
		{
			Camera component = transform.GetComponent<Camera>();
			if (component != null)
			{
				return component;
			}
			transform = transform.parent;
		}
		int num = 1 << t.gameObject.layer;
		Transform transform2 = ((GuiManager.Current != null) ? GuiManager.Current.m_root : null);
		if (transform2 != null)
		{
			foreach (Camera componentsInChild in transform2.GetComponentsInChildren<Camera>(includeInactive: true))
			{
				if ((componentsInChild.cullingMask & num) != 0)
				{
					return componentsInChild;
				}
			}
		}
		foreach (Camera allCamera in Camera.allCameras)
		{
			if ((allCamera.cullingMask & num) != 0)
			{
				return allCamera;
			}
		}
		return null;
	}

	internal static string Describe(Component? window)
	{
		if (window == null)
		{
			return "[gone]";
		}
		Transform transform = window.transform;
		int num = 0;
		Il2CppArrayBase<Renderer> componentsInChildren = window.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer item in componentsInChildren)
		{
			if (item.enabled && item.gameObject.activeInHierarchy)
			{
				num++;
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		Transform parent = transform.parent;
		while (parent != null && stringBuilder.Length < 120)
		{
			stringBuilder.Append('/').Append(parent.name);
			parent = parent.parent;
		}
		return "[" + window.gameObject.name + " active=" + window.gameObject.activeInHierarchy + " world=" + Vec(transform.position) + " local=" + Vec(transform.localPosition) + " scale=" + Vec(transform.lossyScale) + " drawn=" + num + "/" + componentsInChildren.Length + " parents=" + stringBuilder?.ToString() + "]";
	}

	internal static string Vec(Vector3 v)
	{
		return "(" + v.x.ToString("0.#", CultureInfo.InvariantCulture) + ", " + v.y.ToString("0.#", CultureInfo.InvariantCulture) + ", " + v.z.ToString("0.#", CultureInfo.InvariantCulture) + ")";
	}

	internal static string F(float v)
	{
		return v.ToString("0.#", CultureInfo.InvariantCulture);
	}
}
