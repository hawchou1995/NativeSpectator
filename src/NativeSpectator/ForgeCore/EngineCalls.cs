using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace ForgeCore;

public static class EngineCalls
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void ReadVector(IntPtr self, out Vector3 value);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void ReadQuaternion(IntPtr self, out Quaternion value);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void WriteQuaternion(IntPtr self, ref Quaternion value);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void WriteVector(IntPtr self, ref Vector3 value);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void ReadMatrix(IntPtr self, out Matrix4x4 value);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate int ReadInt(IntPtr self);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void ReadScene(out PhysicsSceneHandle scene);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	[return: MarshalAs(UnmanagedType.U1)]
	private delegate bool RaycastTest(ref PhysicsSceneHandle scene, ref RayData ray, float maxDistance, int layerMask, int triggers);

	#pragma warning disable CS0649 // Filled by native ReadScene / ReadBounds out parameters.
	private struct PhysicsSceneHandle
	{
		public int Handle;
	}

	private struct RayData
	{
		public Vector3 Origin;

		public Vector3 Direction;
	}

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	private delegate void ReadBounds(IntPtr self, out BoundsData value);

	private struct BoundsData
	{
		public Vector3 Center;

		public Vector3 Extents;
	}

	#pragma warning restore CS0649

	private static ReadBounds? _bounds;

	private static ReadVector? _position;

	private static ReadVector? _localPosition;

	private static ReadQuaternion? _rotation;

	private static ReadQuaternion? _localRotation;

	private static WriteQuaternion? _setRotation;

	private static WriteQuaternion? _setLocalRotation;

	private static WriteVector? _setPosition;

	private static WriteVector? _setLocalPosition;

	private static ReadMatrix? _view;

	private static ReadMatrix? _projection;

	private static ReadMatrix? _localToWorld;

	private static ReadInt? _pixelHeight;

	private static RaycastTest? _raycast;

	private static PhysicsSceneHandle _scene;

	private static bool _sceneRead;

	private static string? _failure;

	internal static bool HasBounds => _bounds != null;

	public static bool Prepare(out string why)
	{
		why = _failure ?? "";
		if (_failure != null)
		{
			return false;
		}
		if (_position != null)
		{
			return true;
		}
		try
		{
			_position = IL2CPP.ResolveICall<ReadVector>("UnityEngine.Transform::get_position_Injected");
			_rotation = IL2CPP.ResolveICall<ReadQuaternion>("UnityEngine.Transform::get_rotation_Injected");
			_setRotation = IL2CPP.ResolveICall<WriteQuaternion>("UnityEngine.Transform::set_rotation_Injected");
			_setPosition = IL2CPP.ResolveICall<WriteVector>("UnityEngine.Transform::set_position_Injected");
			_localPosition = IL2CPP.ResolveICall<ReadVector>("UnityEngine.Transform::get_localPosition_Injected");
			_setLocalPosition = IL2CPP.ResolveICall<WriteVector>("UnityEngine.Transform::set_localPosition_Injected");
			_localRotation = IL2CPP.ResolveICall<ReadQuaternion>("UnityEngine.Transform::get_localRotation_Injected");
			_setLocalRotation = IL2CPP.ResolveICall<WriteQuaternion>("UnityEngine.Transform::set_localRotation_Injected");
			_localToWorld = IL2CPP.ResolveICall<ReadMatrix>("UnityEngine.Transform::get_localToWorldMatrix_Injected");
			_view = IL2CPP.ResolveICall<ReadMatrix>("UnityEngine.Camera::get_worldToCameraMatrix_Injected");
			_projection = IL2CPP.ResolveICall<ReadMatrix>("UnityEngine.Camera::get_projectionMatrix_Injected");
			_pixelHeight = IL2CPP.ResolveICall<ReadInt>("UnityEngine.Camera::get_pixelHeight");
			_raycast = IL2CPP.ResolveICall<RaycastTest>("UnityEngine.PhysicsScene::Internal_RaycastTest_Injected");
			IL2CPP.ResolveICall<ReadScene>("UnityEngine.Physics::get_defaultPhysicsScene_Injected")(out _scene);
			_sceneRead = true;
			try
			{
				_bounds = IL2CPP.ResolveICall<ReadBounds>("UnityEngine.Renderer::get_bounds_Injected");
			}
			catch (Exception)
			{
				_bounds = null;
			}
			return true;
		}
		catch (Exception ex2)
		{
			_position = null;
			why = (_failure = ex2.ToString());
			return false;
		}
	}

	internal static Vector3 Position(Transform t)
	{
		return Position(t.Pointer);
	}

	internal static Quaternion Rotation(Transform t)
	{
		return Rotation(t.Pointer);
	}

	public static Vector3 Position(IntPtr transform)
	{
		_position(transform, out var value);
		return value;
	}

	public static Quaternion Rotation(IntPtr transform)
	{
		_rotation(transform, out var value);
		return value;
	}

	public static void SetRotation(IntPtr transform, Quaternion rotation)
	{
		_setRotation(transform, ref rotation);
	}

	public static void SetPosition(IntPtr transform, Vector3 position)
	{
		_setPosition(transform, ref position);
	}

	public static void Local(IntPtr transform, out Vector3 position, out Quaternion rotation)
	{
		_localPosition(transform, out position);
		_localRotation(transform, out rotation);
	}

	public static void SetLocal(IntPtr transform, Vector3 position, Quaternion rotation)
	{
		_setLocalPosition(transform, ref position);
		_setLocalRotation(transform, ref rotation);
	}

	public static Matrix4x4 LocalToWorld(IntPtr transform)
	{
		_localToWorld(transform, out var value);
		return value;
	}

	public static Vector3 Point(in Matrix4x4 m, Vector3 v)
	{
		Vector3 result = default(Vector3);
		result.x = m.m00 * v.x + m.m01 * v.y + m.m02 * v.z + m.m03;
		result.y = m.m10 * v.x + m.m11 * v.y + m.m12 * v.z + m.m13;
		result.z = m.m20 * v.x + m.m21 * v.y + m.m22 * v.z + m.m23;
		return result;
	}

	internal static bool Bounds(Renderer r, out Vector3 center, out Vector3 extents)
	{
		center = (extents = default(Vector3));
		if (_bounds == null)
		{
			return false;
		}
		_bounds(r.Pointer, out var value);
		center = value.Center;
		extents = value.Extents;
		return true;
	}

	internal static int PixelHeight(Camera camera)
	{
		return _pixelHeight(camera.Pointer);
	}

	internal static void Matrices(Camera camera, out Matrix4x4 view, out Matrix4x4 projection)
	{
		_view(camera.Pointer, out view);
		_projection(camera.Pointer, out projection);
	}

	internal static bool Blocked(Vector3 from, Vector3 to, int mask)
	{
		float num = to.x - from.x;
		float num2 = to.y - from.y;
		float num3 = to.z - from.z;
		float num4 = MathF.Sqrt(num * num + num2 * num2 + num3 * num3);
		if (num4 < 0.01f || !_sceneRead)
		{
			return false;
		}
		RayData rayData = default(RayData);
		rayData.Origin = from;
		rayData.Direction = new Vector3(num / num4, num2 / num4, num3 / num4);
		RayData ray = rayData;
		return _raycast(ref _scene, ref ray, num4, mask, 1);
	}
}
