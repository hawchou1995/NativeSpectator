using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal static class WorldView
{
	private const float CameraRecheck = 0.5f;

	private static Camera? _camera;

	private static Transform? _transform;

	private static float _nextCamera;

	private static int _frame = -1;

	private static bool _ready;

	private static bool _failed;

	private static ClipTransform _clip;

	private static Vector3 _eye;

	internal static bool Read(out ClipTransform clip, out Vector3 eye)
	{
		int count = Frame.Count;
		if (count != _frame)
		{
			_frame = count;
			_ready = Refresh();
		}
		clip = _clip;
		eye = _eye;
		return _ready;
	}

	private static bool Refresh()
	{
		if (_failed)
		{
			return false;
		}
		if (!EngineCalls.Prepare(out string why))
		{
			_failed = true;
			Plugin.Error("ui-nothing-drawn-over-world-world-points", "Nothing is drawn over the world (world points, enemy health bars, hit feedback): an engine call is missing (" + why + ").");
			return false;
		}
		if (!EngineCalls.HasBounds)
		{
			Plugin.Error("ui-renderer-bounds-call-missing-so-enemy", "The renderer bounds call is missing, so enemy bars without limbs sit on the eyes.");
		}
		float gameTime = Frame.GameTime;
		if (NativeObjects.Gone(_camera) || NativeObjects.Gone(_transform) || gameTime >= _nextCamera)
		{
			_nextCamera = gameTime + 0.5f;
			Camera camera = HudScreen.WorldCamera();
			if (camera == null)
			{
				_camera = null;
				_transform = null;
				return false;
			}
			if (_camera == null || _camera.Pointer != camera.Pointer)
			{
				_camera = camera;
				_transform = camera.transform;
			}
		}
		_eye = EngineCalls.Position(_transform);
		EngineCalls.Matrices(_camera, out var view, out var projection);
		ClipTransform view2 = new ClipTransform(view.m00, view.m01, view.m02, view.m03, view.m10, view.m11, view.m12, view.m13, view.m20, view.m21, view.m22, view.m23, view.m30, view.m31, view.m32, view.m33);
		ClipTransform projection2 = new ClipTransform(projection.m00, projection.m01, projection.m02, projection.m03, projection.m10, projection.m11, projection.m12, projection.m13, projection.m20, projection.m21, projection.m22, projection.m23, projection.m30, projection.m31, projection.m32, projection.m33);
		_clip = ClipTransform.Combine(in view2, in projection2);
		return true;
	}
}
