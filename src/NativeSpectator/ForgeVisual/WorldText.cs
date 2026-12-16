using System;
using ForgeUI;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;

namespace ForgeVisual;

public sealed class WorldText
{
	private static readonly int ZTestMode = Shader.PropertyToID("_ZTestMode");

	private static readonly int GuiZTestMode = Shader.PropertyToID("unity_GUIZTestMode");

	private readonly GameObject _object;

	private readonly Transform _transform;

	private readonly TextMeshPro _text;

	private Material? _material;

	private Transform? _camera;

	private IDisposable? _facing;

	private bool _shown;

	private Vector3 _position;

	private bool _positionKnown;

	public GameObject Root => _object;

	public TextMeshPro Text => _text;

	public bool Alive
	{
		get
		{
			if (_object != null && !_object.WasCollected && _text != null && !_text.WasCollected && _transform != null)
			{
				return !_transform.WasCollected;
			}
			return false;
		}
	}

	public bool Shown
	{
		get
		{
			if (_shown && Alive)
			{
				return _object.activeSelf;
			}
			return false;
		}
	}

	private WorldText(GameObject target, TextMeshPro text)
	{
		_object = target;
		_text = text;
		_transform = target.transform;
	}

	public static WorldText Create(Transform parent, string name)
	{
		return Create(parent, name, WorldTextStyle.Default);
	}

	public static WorldText Create(Transform? parent, string name, WorldTextStyle style)
	{
		GameObject gameObject = new GameObject(name);
		if (parent != null)
		{
			gameObject.transform.SetParent(parent, worldPositionStays: false);
		}
		TextMeshPro textMeshPro = gameObject.AddComponent<TextMeshPro>();
		WorldText worldText = new WorldText(gameObject, textMeshPro);
		try
		{
			UseKitFont(textMeshPro);
			textMeshPro.richText = false;
			textMeshPro.enableAutoSizing = false;
			textMeshPro.enableWordWrapping = true;
			textMeshPro.alignment = style.Alignment;
			textMeshPro.fontSize = style.FontSize;
			textMeshPro.color = style.Color;
			textMeshPro.lineSpacing = style.LineSpacing;
			textMeshPro.rectTransform.pivot = style.Pivot;
			if (style.SceneDepth)
			{
				worldText._material = textMeshPro.fontMaterial;
				OverBackdrop(worldText._material);
			}
		}
		catch
		{
			worldText.Destroy();
			throw;
		}
		gameObject.SetActive(value: false);
		return worldText;
	}

	private static void UseKitFont(TextMeshPro text)
	{
		UIKitFonts.Set set = UIKitFonts.For(text.font, text.fontSharedMaterial, 10);
		if (set != null)
		{
			text.font = set.Regular;
			text.fontSharedMaterial = set.Regular.material;
		}
	}

	public void SetShown(bool shown)
	{
		if (_shown != shown && Alive)
		{
			_object.SetActive(shown);
			_shown = shown;
		}
	}

	public Vector2 SetContent(string content, float lineWidth, float? height = null)
	{
		_text.SetText(content);
		Vector2 preferredValues = _text.GetPreferredValues(content, lineWidth, float.PositiveInfinity);
		_text.rectTransform.sizeDelta = new Vector2(lineWidth, height ?? preferredValues.y);
		if (_material != null)
		{
			SubMeshesOverBackdrop();
		}
		return preferredValues;
	}

	private static void OverBackdrop(Material material)
	{
		material.SetFloat(ZTestMode, 4f);
		material.SetFloat(GuiZTestMode, 4f);
		material.renderQueue = 3002;
	}

	private void SubMeshesOverBackdrop()
	{
		_text.ForceMeshUpdate(ignoreActiveState: true);
		Il2CppReferenceArray<TMP_SubMesh> subTextObjects = _text.m_subTextObjects;
		if (subTextObjects == null)
		{
			return;
		}
		for (int i = 1; i < subTextObjects.Length; i++)
		{
			TMP_SubMesh tMP_SubMesh = subTextObjects[i];
			if (!(tMP_SubMesh == null))
			{
				Material sharedMaterial = tMP_SubMesh.sharedMaterial;
				if (sharedMaterial != null && sharedMaterial.renderQueue != 3002)
				{
					OverBackdrop(sharedMaterial);
				}
				continue;
			}
			break;
		}
	}

	public void SetLocalPosition(Vector3 position)
	{
		if (!_positionKnown || _position.x != position.x || _position.y != position.y || _position.z != position.z)
		{
			_transform.localPosition = position;
			_position = position;
			_positionKnown = true;
		}
	}

	public void FaceCamera(Transform? camera)
	{
		if (camera == null || camera.WasCollected)
		{
			_facing?.Dispose();
			_facing = null;
			_camera = null;
		}
		else if (_facing == null || !(_camera != null) || !(_camera.Pointer == camera.Pointer))
		{
			_facing?.Dispose();
			_facing = CameraFacing.Follow(_transform, Facing.CameraTurn, camera);
			_camera = camera;
		}
	}

	public void Destroy()
	{
		if (_object != null && !_object.WasCollected)
		{
			UnityEngine.Object.Destroy(_object);
		}
		if (_material != null && !_material.WasCollected)
		{
			UnityEngine.Object.Destroy(_material);
		}
		_material = null;
		_shown = false;
		_facing?.Dispose();
		_facing = null;
		_camera = null;
	}
}
