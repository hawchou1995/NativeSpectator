using ForgeCore;
using Player;
using UnityEngine;

namespace ForgeVisual;

public static class CameraShake
{
	public const float Cap = 1f;

	private static readonly ShakeStack Running = new ShakeStack(16);

	public static float Strength => ShakeMath.Setting(Plugin.ShakeStrength.Value);

	public static float Shake(Vector3 at, in ShakeSpec spec, Vector3 direction = default(Vector3))
	{
		Vector3 feet;
		FPSCamera fPSCamera = Camera(out feet);
		if (fPSCamera == null)
		{
			return 0f;
		}
		float amplitude = spec.Amplitude * ShakeMath.Falloff(Vector3.Distance(feet, at), spec.Inner, spec.Range) * Strength;
		return Apply(fPSCamera, amplitude, in spec, direction);
	}

	private static float Apply(FPSCamera camera, float amplitude, in ShakeSpec spec, Vector3 direction)
	{
		amplitude = Running.Admit(Time.time, amplitude, spec.Seconds, 1f);
		if (amplitude <= 0f)
		{
			return 0f;
		}
		if (direction.sqrMagnitude < 1E-08f)
		{
			camera.Shake(spec.Seconds, amplitude, spec.Frequency);
		}
		else
		{
			camera.Shake(spec.Seconds, amplitude, spec.Frequency, direction.normalized);
		}
		return amplitude;
	}

	public static bool InRange(Vector3 at, in ShakeSpec spec)
	{
		if (Camera(out var feet) != null)
		{
			return ShakeMath.Falloff(Vector3.Distance(feet, at), spec.Inner, spec.Range) > 0f;
		}
		return false;
	}

	public static float ShakeHere(in ShakeSpec spec, Vector3 direction = default(Vector3))
	{
		Vector3 feet;
		FPSCamera fPSCamera = Camera(out feet);
		if (!(fPSCamera == null))
		{
			return Apply(fPSCamera, spec.Amplitude * Strength, in spec, direction);
		}
		return 0f;
	}

	public static float Kick(Vector3 direction, float amplitude, float seconds = 0.25f, float frequency = 6f)
	{
		Vector3 feet;
		FPSCamera fPSCamera = Camera(out feet);
		if (fPSCamera == null || direction.sqrMagnitude < 1E-08f)
		{
			return 0f;
		}
		amplitude = Running.Admit(Time.time, amplitude * Strength, seconds, 1f);
		if (amplitude > 0f)
		{
			fPSCamera.Shake(seconds, amplitude, frequency, direction.normalized);
		}
		return amplitude;
	}

	internal static void Clear()
	{
		Running.Clear();
	}

	private static FPSCamera? Camera(out Vector3 feet)
	{
		feet = default(Vector3);
		PlayerAgent local = Players.Local;
		if (local == null || local.WasCollected)
		{
			return null;
		}
		FPSCamera fPSCamera = local.FPSCamera;
		if (fPSCamera == null || fPSCamera.WasCollected)
		{
			return null;
		}
		feet = local.transform.position;
		return fPSCamera;
	}
}
