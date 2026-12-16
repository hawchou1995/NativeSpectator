using System;
using UnityEngine;

namespace ForgeCore;

internal static class OffscreenCamera
{
	private static Camera? _camera;

	internal static void Render(RenderTexture target, Action<Camera> setup)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (setup == null)
		{
			throw new ArgumentNullException("setup");
		}
		Camera camera = Get();
		camera.cullingMask = 0;
		camera.clearFlags = CameraClearFlags.Color;
		camera.backgroundColor = Color.clear;
		camera.orthographic = false;
		camera.fieldOfView = 60f;
		camera.nearClipPlane = 0.3f;
		camera.farClipPlane = 1000f;
		camera.allowHDR = false;
		camera.allowMSAA = false;
		camera.useOcclusionCulling = false;
		setup(camera);
		camera.targetTexture = target;
		try
		{
			camera.Render();
		}
		finally
		{
			camera.targetTexture = null;
		}
	}

	private static Camera Get()
	{
		if (!NativeObjects.Gone(_camera))
		{
			return _camera;
		}
		GameObject obj = new GameObject("ForgeCore offscreen camera")
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		UnityEngine.Object.DontDestroyOnLoad(obj);
		_camera = obj.AddComponent<Camera>();
		_camera.enabled = false;
		return _camera;
	}
}
