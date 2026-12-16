using System;
using ForgeCore;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeUI;

internal static class ScreenLayer
{
	internal sealed class User
	{
		private bool _on;

		private int _generation = -1;

		internal void Use(bool on)
		{
			if (_generation != Generation)
			{
				_on = false;
				_generation = Generation;
			}
			if (_on != on)
			{
				_on = on;
				_users += (on ? 1 : (-1));
				if (_users < 0)
				{
					_users = 0;
				}
				Refresh();
			}
		}

		internal void Reset()
		{
			_on = false;
			_generation = Generation;
		}
	}

	private static GameObject? _root;

	private static Camera? _camera;

	private static Mesh? _quad;

	private static int _users;

	private static bool _unavailable;

	internal static readonly ScreenArbiter Arbiter = new ScreenArbiter();

	internal static int Layer { get; private set; }

	internal static int Width { get; private set; }

	internal static int Height { get; private set; }

	internal static float Aspect { get; private set; } = 1f;

	internal static int Generation { get; private set; }

	internal static Mesh Quad => _quad;

	internal static void Refresh()
	{
		if (!(_root == null) && !_root.WasCollected)
		{
			bool flag = _users > 0 && !HudFocus.Away;
			if (_root.activeSelf != flag)
			{
				_root.SetActive(flag);
			}
			if (_camera.enabled != flag)
			{
				_camera.enabled = flag;
			}
		}
	}

	internal static bool Ensure()
	{
		if (_unavailable)
		{
			return false;
		}
		if (_root != null && !_root.WasCollected && Width == Frame.ScreenWidth && Height == Frame.ScreenHeight)
		{
			return true;
		}
		try
		{
			Build();
		}
		catch (Exception ex)
		{
			_unavailable = true;
			Plugin.Error("ui-screen-overlay-layer", "The screen overlay layer could not be built; screen overlays are off: " + ex);
			return false;
		}
		return true;
	}

	private static void Build()
	{
		if (_root != null && !_root.WasCollected)
		{
			UnityEngine.Object.Destroy(_root);
		}
		if (_quad != null && !_quad.WasCollected)
		{
			UnityEngine.Object.Destroy(_quad);
		}
		Width = Frame.ScreenWidth;
		Height = Frame.ScreenHeight;
		Aspect = (float)Width / (float)Math.Max(1, Height);
		Layer = SpareLayers.Unseen();
		if (Layer < 0)
		{
			Plugin.Error("ui-screen-layer-no-spare-layer", "No layer is left that no camera draws; full-screen effects use layer 31, which other cameras also draw.");
			Layer = 31;
		}
		_root = new GameObject("ForgeUI.Screen")
		{
			layer = Layer
		};
		UnityEngine.Object.DontDestroyOnLoad(_root);
		GameObject gameObject = new GameObject("Camera");
		gameObject.layer = Layer;
		gameObject.transform.SetParent(_root.transform, worldPositionStays: false);
		_camera = gameObject.AddComponent<Camera>();
		_camera.orthographic = true;
		_camera.orthographicSize = 0.5f;
		_camera.nearClipPlane = 0.1f;
		_camera.farClipPlane = 5f;
		_camera.clearFlags = CameraClearFlags.Depth;
		_camera.cullingMask = 1 << Layer;
		_camera.depth = 500f;
		_camera.allowHDR = false;
		_camera.allowMSAA = false;
		_camera.useOcclusionCulling = false;
		_camera.enabled = false;
		_quad = new Mesh
		{
			name = "ForgeUI.Screen.Quad",
			hideFlags = HideFlags.HideAndDontSave
		};
		_quad.vertices = new Vector3[4]
		{
			new Vector3(-0.5f, -0.5f, 0f),
			new Vector3(0.5f, -0.5f, 0f),
			new Vector3(-0.5f, 0.5f, 0f),
			new Vector3(0.5f, 0.5f, 0f)
		};
		_quad.triangles = new int[6] { 0, 2, 1, 2, 3, 1 };
		_quad.uv = new Vector2[4]
		{
			new Vector2(0f, 0f),
			new Vector2(1f, 0f),
			new Vector2(0f, 1f),
			new Vector2(1f, 1f)
		};
		_quad.RecalculateBounds();
		_root.SetActive(value: false);
		_users = 0;
		Generation++;
	}

	internal static Material Material(Shader shader, Color colour, int queue)
	{
		return new Material(shader)
		{
			color = colour,
			renderQueue = queue,
			hideFlags = HideFlags.HideAndDontSave
		};
	}

	internal static GameObject Group(string name)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.layer = Layer;
		gameObject.transform.SetParent(_root.transform, worldPositionStays: false);
		return gameObject;
	}

	internal static GameObject Piece(string name, Mesh mesh, Material material, GameObject? parent = null)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.layer = Layer;
		gameObject.transform.SetParent((parent ?? _root).transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0f, 1f);
		gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = material;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer.receiveShadows = false;
		return gameObject;
	}

	internal static Vector3 At(float u, float v)
	{
		return new Vector3((u - 0.5f) * Aspect, v - 0.5f, 0f);
	}

	internal static void RenderOnce()
	{
		if (!(_root == null) && !_root.WasCollected && !(_camera == null))
		{
			bool activeSelf = _root.activeSelf;
			bool enabled = _camera.enabled;
			RenderTexture temporary = RenderTexture.GetTemporary(16, 16, 0);
			_root.SetActive(value: true);
			_camera.enabled = false;
			_camera.targetTexture = temporary;
			_camera.Render();
			_camera.targetTexture = null;
			_camera.enabled = enabled;
			_root.SetActive(activeSelf);
			RenderTexture.ReleaseTemporary(temporary);
		}
	}
}
