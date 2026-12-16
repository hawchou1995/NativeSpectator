using System;
using CullingSystem;
using ForgeUI;
using LevelGeneration;
using Player;
using UnityEngine;

namespace ForgeCore;

public sealed class CameraLease : IDisposable
{
	private static readonly CameraLeaseBook Book = new CameraLeaseBook();

	private static bool _watchingDown;

	private static Vector3 _writtenTarget;

	private static float _appliedLift;

	private static float _gameNear;

	private static bool _nearApplied;

	private readonly CameraLeaseBook.Entry _entry;

	private const float OrbitRadius = 0.2f;

	private bool _orbiting;

	private float _orbitOut;

	private Quaternion _orbitFromRotation;

	private const float CullMoveSquared = 1f;

	private const float CullEverySeconds = 0.25f;

	private const float CullFloorReach = 40f;

	private static C_Node? _cullNode;

	private static Vector3 _cullAt;

	private static Vector3 _cullPointAt;

	private static bool _cullMoved;

	private static float _cullNext;

	public string Owner => _entry.Owner;

	public bool IsHeld => Book.Holds(_entry);

	public bool OwnsView => Book.Owns(_entry);

	private CameraLease(CameraLeaseBook.Entry entry)
	{
		_entry = entry;
	}

	public static CameraLease Take(string modId)
	{
		WatchDown();
		PlayerAgent local = Players.Local;
		FPSCamera fPSCamera = ((local == null || local.WasCollected) ? null : local.FPSCamera);
		if (Book.Count == 0 && fPSCamera != null && !fPSCamera.WasCollected)
		{
			_writtenTarget = fPSCamera.m_posOffsetTarget;
		}
		return new CameraLease(Book.Take(modId));
	}

	public void Lift(float meters)
	{
		_entry.Lift = meters;
		Apply();
	}

	public void NearClip(float? plane)
	{
		_entry.NearClip = plane ?? float.NaN;
		Apply();
	}

	public bool Look(Vector3 position, Quaternion rotation, Vector3? room = null)
	{
		if (!OwnsView)
		{
			return false;
		}
		PlayerAgent local = Players.Local;
		FPSCamera fPSCamera = ((local == null || local.WasCollected) ? null : local.FPSCamera);
		if (fPSCamera == null || fPSCamera.WasCollected)
		{
			return false;
		}
		Transform transform = fPSCamera.transform;
		CullFrom(local, position, room);
		Light light = ((local.Inventory != null) ? local.Inventory.m_flashlight : null);
		if (light == null || light.WasCollected)
		{
			transform.SetPositionAndRotation(position, rotation);
			fPSCamera.OverridePositionAndRotation(position, rotation);
			return true;
		}
		Transform transform2 = light.transform;
		Quaternion quaternion = Quaternion.Inverse(transform.rotation);
		Vector3 vector = quaternion * (transform2.position - transform.position);
		Quaternion quaternion2 = quaternion * transform2.rotation;
		transform.SetPositionAndRotation(position, rotation);
		fPSCamera.OverridePositionAndRotation(position, rotation);
		if (Vec.SqrLength(vector) <= 1f)
		{
			transform2.SetPositionAndRotation(position + rotation * vector, rotation * quaternion2);
		}
		return true;
	}

	public float Orbit(Vector3 focus, float yaw, float pitch, float distance, float shoulder, float blendSeconds, bool leaving = false)
	{
		PlayerAgent local = Players.Local;
		FPSCamera fPSCamera = ((local == null || local.WasCollected) ? null : local.FPSCamera);
		if (fPSCamera == null || fPSCamera.WasCollected)
		{
			return 0f;
		}
		if (!_orbiting)
		{
			_orbiting = true;
			_orbitOut = 0f;
			_orbitFromRotation = fPSCamera.transform.rotation;
		}
		_orbitOut = OrbitMath.Blend(_orbitOut, !leaving, Frame.DeltaTime, blendSeconds);
		Quaternion quaternion = Quaternion.Euler(pitch, yaw, 0f);
		Vector3 vector = quaternion * new Vector3(shoulder, 0f, 0f - distance);
		float num = Vec.Length(vector);
		float num2 = num;
		if (num > 0.001f && Physics.SphereCast(focus, 0.2f, vector / num, out var hitInfo, num, LayerManager.MASK_WORLD, QueryTriggerInteraction.Ignore))
		{
			num2 = OrbitMath.Pulled(hitInfo.distance, num, 0.2f);
		}
		Vector3 b = focus + ((num > 0.001f) ? (vector / num * num2) : Vec.Zero);
		float t = Ease.Smoothstep(_orbitOut);
		Look(Vector3.Lerp(local.EyePosition, b, t), Quaternion.Slerp(_orbitFromRotation, quaternion, t));
		if (leaving && _orbitOut <= 0f)
		{
			_orbiting = false;
		}
		return _orbitOut;
	}

	private static void CullFrom(PlayerAgent agent, Vector3 position, Vector3? room)
	{
		C_MovingCuller c_MovingCuller = ((C_Camera.Current != null) ? C_Camera.Current.m_cullAgent : null);
		if (c_MovingCuller == null || c_MovingCuller.WasCollected)
		{
			return;
		}
		Vector3 vector = room ?? position;
		float unscaledTime = Frame.UnscaledTime;
		if (!_cullMoved || Vec.SqrLength(position - _cullAt) >= 1f || Vec.SqrLength(vector - _cullPointAt) >= 1f || unscaledTime >= _cullNext)
		{
			_cullMoved = true;
			_cullAt = position;
			_cullPointAt = vector;
			_cullNext = unscaledTime + 0.25f;
			object obj = RoomAt(position);
			if (obj == null)
			{
				if (room.HasValue)
				{
					Vector3 valueOrDefault = room.GetValueOrDefault();
					obj = RoomAt(valueOrDefault);
				}
				else
				{
					obj = null;
				}
			}
			C_Node c_Node = (C_Node)obj;
			if (c_Node != null)
			{
				_cullNode = c_Node;
			}
		}
		Put(c_MovingCuller, _cullNode, position);
	}

	private static void Put(C_MovingCuller culler, C_Node? node, Vector3 position)
	{
		if (node != null)
		{
			if (culler.CurrentNode?.Pointer != node.Pointer)
			{
				culler.SetCurrentNode(node);
			}
			culler.m_position = position;
			culler.lastCrossCheckPos = position;
		}
	}

	private static C_Node? RoomAt(Vector3 at)
	{
		if (Dimension.TryGetCourseNodeFromPos(at, out var courseNode) && courseNode != null && courseNode.m_cullNode != null)
		{
			return courseNode.m_cullNode;
		}
		if (!Physics.Raycast(at, Vec.Down, out var hitInfo, 40f, LayerManager.MASK_WORLD))
		{
			return null;
		}
		if (!Dimension.TryGetCourseNodeFromPos(hitInfo.point + Vec.Up * 0.3f, out courseNode) || courseNode == null)
		{
			return null;
		}
		return courseNode.m_cullNode;
	}

	private static void CullFromPlayer()
	{
		if (_cullMoved)
		{
			_cullMoved = false;
			_cullNode = null;
			PlayerAgent local = Players.Local;
			C_MovingCuller c_MovingCuller = ((C_Camera.Current != null && !C_Camera.Current.WasCollected) ? C_Camera.Current.m_cullAgent : null);
			if (!(local == null) && !local.WasCollected && !(c_MovingCuller == null) && !c_MovingCuller.WasCollected)
			{
				Put(c_MovingCuller, RoomAt(local.Position), local.Position);
				c_MovingCuller.UpdatePosition(local.DimensionIndex, local.Position);
				c_MovingCuller.RefreshNode(local.DimensionIndex);
			}
		}
	}

	public void Dispose()
	{
		bool ownsView = OwnsView;
		if (!Book.Release(_entry))
		{
			return;
		}
		Apply();
		if (ownsView)
		{
			PlayerAgent local = Players.Local;
			FPSCamera fPSCamera = ((local == null || local.WasCollected) ? null : local.FPSCamera);
			if (fPSCamera != null && !fPSCamera.WasCollected)
			{
				fPSCamera.m_hasPositionOverride = false;
				fPSCamera.m_hasRotationOverride = false;
			}
			CullFromPlayer();
		}
	}

	internal static void ReleaseAll()
	{
		Book.ReleaseAll();
		Apply();
		try
		{
			CullFromPlayer();
		}
		catch (Exception ex)
		{
			Log.For("ForgeCore").ErrorOnce("core-views-culling-could-not-go-back", "The view's culling could not go back to the player: " + ex.Message);
		}
	}

	private static void WatchDown()
	{
		if (!_watchingDown)
		{
			GameEvents.LocalPlayerDown += delegate
			{
				ReleaseAll();
			};
			_watchingDown = true;
		}
	}

	private static void Apply()
	{
		PlayerAgent local = Players.Local;
		FPSCamera fPSCamera = ((local == null || local.WasCollected) ? null : local.FPSCamera);
		if (fPSCamera == null || fPSCamera.WasCollected)
		{
			_appliedLift = 0f;
			_nearApplied = false;
			return;
		}
		if (Book.Count == 0)
		{
			fPSCamera.m_hasPositionOverride = false;
			fPSCamera.m_hasRotationOverride = false;
		}
		ApplyLift(fPSCamera, Book.Lift);
		ApplyNear(fPSCamera, Book.NearClip);
	}

	private static void ApplyLift(FPSCamera camera, float lift)
	{
		Vector3 posOffsetTarget = camera.m_posOffsetTarget;
		if (posOffsetTarget != _writtenTarget)
		{
			posOffsetTarget += Vec.Up * _appliedLift;
			camera.m_posOffsetTarget = posOffsetTarget;
			_writtenTarget = posOffsetTarget;
		}
		if (!(Math.Abs(lift - _appliedLift) < 0.0001f))
		{
			Vector3 vector = Vec.Up * (lift - _appliedLift);
			_appliedLift = lift;
			camera.m_posOffset += vector;
			camera.m_posOffsetStart += vector;
			camera.m_posOffsetTarget += vector;
			_writtenTarget = camera.m_posOffsetTarget;
		}
	}

	private static void ApplyNear(FPSCamera camera, float plane)
	{
		Camera camera2 = camera.m_camera;
		if (camera2 == null || camera2.WasCollected)
		{
			return;
		}
		if (float.IsNaN(plane))
		{
			if (_nearApplied)
			{
				_nearApplied = false;
				camera2.nearClipPlane = _gameNear;
			}
			return;
		}
		if (!_nearApplied)
		{
			_gameNear = camera2.nearClipPlane;
			_nearApplied = true;
		}
		camera2.nearClipPlane = plane;
	}
}
