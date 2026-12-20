using System;
using System.Collections.Generic;
using ForgeCore;
using Player;
using UnityEngine;

namespace ForgeVisual;

public static class CameraFacing
{
	private sealed class Follower : IDisposable
	{
		internal readonly Transform Target;

		internal readonly Facing Facing;

		internal readonly Quaternion Offset;

		internal readonly Transform? Camera;

		internal bool Ended;

		internal Follower(Transform target, Facing facing, Quaternion offset, Transform? camera)
		{
			Target = target;
			Facing = facing;
			Offset = offset;
			Camera = camera;
		}

		public void Dispose()
		{
			Ended = true;
		}
	}

	private static readonly List<Follower> Followers = new List<Follower>();

	private static readonly Vector3 Up = new Vector3(0f, 1f, 0f);

	private static Transform? _local;

	private static IDisposable? _preCull;

	private static bool _due;

	public static Quaternion? Turn(Facing facing, Vector3 at, Vector3 eye, Quaternion cameraRotation, Quaternion offset)
	{
		Vector3 vector;
		switch (facing)
		{
		case Facing.CameraTurn:
			return cameraRotation * offset;
		default:
			vector = new Vector3(eye.x - at.x, 0f, eye.z - at.z);
			break;
		case Facing.AwayFromCamera:
			vector = at - eye;
			break;
		}
		Vector3 forward = vector;
		if (forward.x * forward.x + forward.y * forward.y + forward.z * forward.z < 1E-10f)
		{
			return null;
		}
		return ((facing == Facing.AwayFromCamera) ? Quaternion.LookRotation(forward) : Quaternion.LookRotation(forward, Up)) * offset;
	}

	public static IDisposable Follow(Transform target, Facing facing, Quaternion offset, Transform? camera = null)
	{
		Follower follower = new Follower(target, facing, offset, camera);
		Followers.Add(follower);
		if (_preCull == null)
		{
			_preCull = Frame.OnPreCull("HawChow.NativeSpectator.Core", PreCull);
		}
		return follower;
	}

	public static IDisposable Follow(Transform target, Facing facing, Transform? camera = null)
	{
		return Follow(target, facing, Quaternion.identity, camera);
	}

	internal static void NewFrame()
	{
		_due = true;
	}

	private static void PreCull(Camera _)
	{
		if (!_due)
		{
			return;
		}
		_due = false;
		try
		{
			TickAll();
		}
		catch (Exception error)
		{
			Scene.StepFailed("camera facing", error);
		}
	}

	private static void TickAll()
	{
		IntPtr intPtr = IntPtr.Zero;
		Vector3 eye = default(Vector3);
		Quaternion cameraRotation = default(Quaternion);
		for (int num = Followers.Count - 1; num >= 0; num--)
		{
			Follower follower = Followers[num];
			if (follower.Ended || NativeObjects.Gone(follower.Target))
			{
				follower.Ended = true;
				List<Follower> followers = Followers;
				int index = num;
				List<Follower> followers2 = Followers;
				followers[index] = followers2[followers2.Count - 1];
				Followers.RemoveAt(Followers.Count - 1);
			}
			else
			{
				Transform transform = follower.Camera ?? LocalCamera();
				if (!NativeObjects.Gone(transform))
				{
					if (transform.Pointer != intPtr)
					{
						intPtr = transform.Pointer;
						eye = transform.position;
						cameraRotation = transform.rotation;
					}
					Quaternion? quaternion = Turn(follower.Facing, follower.Target.position, eye, cameraRotation, follower.Offset);
					if (quaternion.HasValue)
					{
						Quaternion valueOrDefault = quaternion.GetValueOrDefault();
						follower.Target.rotation = valueOrDefault;
					}
				}
			}
		}
		if (Followers.Count == 0 && _preCull != null)
		{
			_preCull.Dispose();
			_preCull = null;
		}
	}

	private static Transform? LocalCamera()
	{
		if (!NativeObjects.Gone(_local))
		{
			return _local;
		}
		PlayerAgent local = Players.Local;
		FPSCamera fPSCamera = ((local == null || local.WasCollected) ? null : local.FPSCamera);
		return _local = ((fPSCamera == null || fPSCamera.WasCollected) ? null : fPSCamera.transform);
	}
}
