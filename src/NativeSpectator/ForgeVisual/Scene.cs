using System;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

internal static class Scene
{
	private static int _eyeFrame = -1;

	private static Vector3 _eye;

	private static bool _hasEye;

	private static float _tanHalfFov = 0.7f;

	private static Vector3 _forward = Vector3.forward;

	private static float _tanCone = 2f;

	private static Camera? _camera;

	private static readonly int SoftDepthId = Shader.PropertyToID("_ForgeSoftDepth");

	private static float _softDepth = -1f;

	private static IntPtr _softCamera;

	internal static float Now { get; private set; }

	internal static float Delta { get; private set; }

	internal static Vector3 Eye
	{
		get
		{
			ReadEye();
			return _eye;
		}
	}

	internal static bool HasEye
	{
		get
		{
			ReadEye();
			return _hasEye;
		}
	}

	internal static Camera? EyeCamera
	{
		get
		{
			ReadEye();
			return _camera;
		}
	}

	internal static Vector3 EyeForward
	{
		get
		{
			ReadEye();
			return _forward;
		}
	}

	internal static float TanCone
	{
		get
		{
			ReadEye();
			return _tanCone;
		}
	}

	internal static float TanHalfFov
	{
		get
		{
			ReadEye();
			return _tanHalfFov;
		}
	}

	internal static int WorldMask => LayerManager.MASK_WORLD;

	internal static void Subscribe()
	{
		GameEvents.LevelEnded += delegate
		{
			LitMaterial.SweepDead();
			Clear();
		};
		GameEvents.CheckpointReloaded += delegate
		{
			Clear();
		};
	}

	internal static void Tick()
	{
		Now = Frame.GameTime;
		Delta = Frame.DeltaTime;
		ReadEye();
		try
		{
			PoseCopy.RestoreHeld();
		}
		catch (Exception error)
		{
			StepFailed("held items", error);
		}
		try
		{
			Ambient.Tick(Delta);
		}
		catch (Exception error2)
		{
			StepFailed("ambient", error2);
		}
		try
		{
			SpritePool.Tick(Now);
		}
		catch (Exception error3)
		{
			StepFailed("sprites", error3);
		}
		try
		{
			PointLights.Tick(Now);
		}
		catch (Exception error4)
		{
			StepFailed("point lights", error4);
		}
		try
		{
			Fx.Tick(Now);
		}
		catch (Exception error5)
		{
			StepFailed("effects", error5);
		}
		try
		{
			FxInstancePool.TickAll(Now);
		}
		catch (Exception error6)
		{
			StepFailed("effect instances", error6);
		}
		try
		{
			GroundMarker.TickAll(Now);
		}
		catch (Exception error7)
		{
			StepFailed("ground markers", error7);
		}
		try
		{
			Beams.TickAll(Now);
		}
		catch (Exception error8)
		{
			StepFailed("beams", error8);
		}
		try
		{
			Trails.Tick(Now);
		}
		catch (Exception error9)
		{
			StepFailed("trails", error9);
		}
		try
		{
			GlowSpot.TickAll(Now);
		}
		catch (Exception error10)
		{
			StepFailed("glow spots", error10);
		}
		try
		{
			Persons.Tick(Now);
		}
		catch (Exception error11)
		{
			StepFailed("hidden persons", error11);
		}
	}

	internal static void StepFailed(string step, Exception error)
	{
		Plugin.Logger.ErrorOnce("visual-frame-update-failed", "ForgeVisual frame update (" + step + ") failed: " + error);
	}

	private static void ReadEye()
	{
		int count = Frame.Count;
		if (_eyeFrame == count)
		{
			return;
		}
		_eyeFrame = count;
		Camera camera = (_camera = Players.WorldCamera());
		Transform transform = ((camera == null) ? null : camera.transform);
		_hasEye = transform != null;
		if (transform != null)
		{
			_eye = transform.position;
			_forward = transform.forward;
		}
		if (camera != null)
		{
			_tanHalfFov = Mathf.Tan(camera.fieldOfView * 0.5f * ((float)Math.PI / 180f));
			_tanCone = CullMath.TanCone(_tanHalfFov, camera.aspect);
			if (camera.Pointer != _softCamera)
			{
				_softCamera = camera.Pointer;
				SoftDepth(camera);
			}
		}
	}

	private static void SoftDepth(Camera camera)
	{
		float num = ((camera.actualRenderingPath == RenderingPath.DeferredShading || (camera.depthTextureMode & DepthTextureMode.Depth) != 0) ? 1f : 0f);
		if (num != _softDepth)
		{
			_softDepth = num;
			Shader.SetGlobalFloat(SoftDepthId, num);
		}
	}

	internal static void Clear()
	{
		_softCamera = IntPtr.Zero;
		FirstPersonArms.StopAll();
		JointPlayer.StopAll();
		PoseCopy.StopAll();
		HeldOff.Forget();
		Persons.Clear();
		SpritePool.Clear();
		PointLights.Clear();
		CameraShake.Clear();
		FxInstancePool.ClearAll();
		ParticlePool.ClearAll();
		Fx.Clear();
		GroundMarker.ClearAll();
		Beams.ClearAll();
		Trails.ClearAll();
		GlowSpot.ClearAll();
		OutlineDraw.Clear();
	}
}
