using System;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal static class HudScreen
{
	private const float Rescan = 1f;

	private static readonly ScreenSampler Sampler = new ScreenSampler();

	private static Camera? _camera;

	private static float _nextScan;

	private static bool _missingLogged;

	private static Plane _plane;

	private static Transform? _list;

	internal static float CentreX;

	internal static float CentreY;

	internal static float HalfWidth;

	internal static float HalfHeight;

	private static int _worldCameraFrame = -1;

	private static Camera? _worldCamera;

	internal static int Version => Sampler.Version;

	internal static Camera? Camera
	{
		get
		{
			if (!(_camera != null) || _camera.WasCollected)
			{
				return null;
			}
			return _camera;
		}
	}

	internal static void Reset()
	{
		Sampler.Reset();
	}

	internal static bool Measure(PUI_Inventory list)
	{
		Camera camera = HudCamera(list);
		if (camera == null)
		{
			return false;
		}
		Transform transform = (_list = list.transform);
		_plane = new Plane(transform.forward, transform.position);
		ScreenKey key = new ScreenKey(Frame.ScreenWidth, Frame.ScreenHeight, camera.orthographic ? camera.orthographicSize : camera.fieldOfView, transform.lossyScale.x);
		ScreenSample? sample = null;
		if (Sampler.Sampling && OnList(camera, 0.5f, 0.5f, out var local, out var depth) && OnList(camera, 0f, 0.5f, out var local2, out depth) && OnList(camera, 1f, 0.5f, out var local3, out depth) && OnList(camera, 0.5f, 0f, out var local4, out depth) && OnList(camera, 0.5f, 1f, out var local5, out depth))
		{
			sample = new ScreenSample(local.x, local.y, Math.Abs(local3.x - local2.x) / 2f, Math.Abs(local5.y - local4.y) / 2f);
		}
		Sampler.Add(in key, sample);
		if (!Sampler.Ready)
		{
			return false;
		}
		ScreenSample settled = Sampler.Settled;
		CentreX = settled.CentreX;
		CentreY = settled.CentreY;
		HalfWidth = settled.HalfWidth;
		HalfHeight = settled.HalfHeight;
		return true;
	}

	private static bool OnList(Camera camera, float vx, float vy, out Vector3 local, out float depth)
	{
		local = default(Vector3);
		Ray ray = camera.ViewportPointToRay(new Vector3(vx, vy, 0f));
		if (!_plane.Raycast(ray, out depth) || !float.IsFinite(depth) || depth <= 0f)
		{
			return false;
		}
		local = _list.InverseTransformPoint(ray.GetPoint(depth));
		if (float.IsFinite(local.x))
		{
			return float.IsFinite(local.y);
		}
		return false;
	}

	internal static bool Project(Bounds bounds, ref float left, ref float bottom, ref float right, ref float top)
	{
		Camera camera = Camera;
		if (camera == null || _list == null)
		{
			return false;
		}
		Vector3 min = bounds.min;
		Vector3 max = bounds.max;
		if (max.x - min.x <= 1E-06f && max.y - min.y <= 1E-06f)
		{
			return false;
		}
		bool result = false;
		for (int i = 0; i < 8; i++)
		{
			Vector3 position = new Vector3(((i & 1) == 0) ? min.x : max.x, ((i & 2) == 0) ? min.y : max.y, ((i & 4) == 0) ? min.z : max.z);
			Vector3 vector = camera.WorldToViewportPoint(position);
			if (!(vector.z <= 0f) && OnList(camera, vector.x, vector.y, out var local, out var _))
			{
				left = Math.Min(left, local.x);
				right = Math.Max(right, local.x);
				bottom = Math.Min(bottom, local.y);
				top = Math.Max(top, local.y);
				result = true;
			}
		}
		return result;
	}

	internal static bool FromViewport(float vx, float vy, out float x, out float y)
	{
		float depth = (x = (y = 0f));
		Camera camera = Camera;
		if (camera == null || _list == null || !OnList(camera, vx, vy, out var local, out depth))
		{
			return false;
		}
		x = local.x;
		y = local.y;
		return true;
	}

	internal static bool ToViewport(HudBox box, out Vector2 low, out Vector2 high)
	{
		low = (high = default(Vector2));
		Camera camera = Camera;
		if (camera == null || _list == null)
		{
			return false;
		}
		Vector3 vector = camera.WorldToViewportPoint(_list.TransformPoint(new Vector3(box.Left, box.Bottom, 0f)));
		Vector3 vector2 = camera.WorldToViewportPoint(_list.TransformPoint(new Vector3(box.Right, box.Top, 0f)));
		low = new Vector2(Math.Min(vector.x, vector2.x), Math.Min(vector.y, vector2.y));
		high = new Vector2(Math.Max(vector.x, vector2.x), Math.Max(vector.y, vector2.y));
		return true;
	}

	internal static bool WorldToHud(HudElement element, Vector3 world, out Vector2 point, out bool behind)
	{
		point = default(Vector2);
		behind = false;
		if (HalfWidth <= 0f)
		{
			return false;
		}
		Camera camera = WorldCamera();
		if (camera == null)
		{
			return false;
		}
		Vector3 vector = camera.WorldToViewportPoint(world);
		behind = vector.z < 0f;
		(float X, float Y) tuple = ScreenMath.ViewportToHud(vector.x, vector.y, HalfWidth, HalfHeight);
		float item = tuple.X;
		float item2 = tuple.Y;
		point = new Vector2(item, item2);
		return true;
	}

	internal static Camera? WorldCamera()
	{
		int count = Frame.Count;
		if (_worldCameraFrame == count && (_worldCamera == null || !_worldCamera.WasCollected))
		{
			return _worldCamera;
		}
		_worldCameraFrame = count;
		return _worldCamera = Players.WorldCamera();
	}

	private static Camera? HudCamera(PUI_Inventory list)
	{
		if (_camera != null && !_camera.WasCollected)
		{
			return _camera;
		}
		_camera = null;
		float gameTime = Frame.GameTime;
		if (gameTime < _nextScan)
		{
			return null;
		}
		_nextScan = gameTime + 1f;
		int num = 1 << list.gameObject.layer;
		Transform transform = ((GuiManager.Current != null) ? GuiManager.Current.m_root : null);
		if (transform != null)
		{
			foreach (Camera componentsInChild in transform.GetComponentsInChildren<Camera>(includeInactive: true))
			{
				if ((componentsInChild.cullingMask & num) != 0)
				{
					return Found(componentsInChild);
				}
			}
		}
		foreach (Camera allCamera in UnityEngine.Camera.allCameras)
		{
			if ((allCamera.cullingMask & num) != 0)
			{
				return Found(allCamera);
			}
		}
		if (!_missingLogged)
		{
			_missingLogged = true;
			Plugin.Error("ui-no-camera-draws-hud-layer-hud", "No camera draws the HUD layer " + list.gameObject.layer + "; HUD elements stay off.");
		}
		return null;
	}

	private static Camera Found(Camera camera)
	{
		_camera = camera;
		return camera;
	}
}
