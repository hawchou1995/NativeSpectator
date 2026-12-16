using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeCore;

public static class StaticColliders
{
	public static int Layer(string name)
	{
		int num = LayerMask.NameToLayer(name);
		if (num < 0)
		{
			throw new InvalidOperationException("static-collider-layer-missing: " + name);
		}
		return num;
	}

	public static bool Navigable(int layer)
	{
		return (LayerManager.MASK_UNITY_NAVMESH_GENERATION & (1 << layer)) != 0;
	}

	public static GameObject Node(Transform parent, string name, int layer, Vector3 position, Quaternion rotation, Vector3 scale)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.layer = layer;
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localRotation = rotation;
		gameObject.transform.localScale = scale;
		return gameObject;
	}

	public static void Box(GameObject node, Vector3 center, Vector3 size)
	{
		BoxCollider boxCollider = node.AddComponent<BoxCollider>();
		boxCollider.isTrigger = false;
		boxCollider.center = center;
		boxCollider.size = size;
	}

	public static void Sphere(GameObject node, Vector3 center, float radius)
	{
		SphereCollider sphereCollider = node.AddComponent<SphereCollider>();
		sphereCollider.isTrigger = false;
		sphereCollider.center = center;
		sphereCollider.radius = radius;
	}

	public static void Capsule(GameObject node, Vector3 center, float radius, float height, int direction)
	{
		CapsuleCollider capsuleCollider = node.AddComponent<CapsuleCollider>();
		capsuleCollider.isTrigger = false;
		capsuleCollider.center = center;
		capsuleCollider.radius = radius;
		capsuleCollider.height = height;
		capsuleCollider.direction = direction;
	}

	public static void MeshCollider(GameObject node, Mesh mesh)
	{
		MeshCollider meshCollider = node.AddComponent<MeshCollider>();
		meshCollider.isTrigger = false;
		meshCollider.convex = false;
		meshCollider.sharedMesh = mesh;
	}

	public static Mesh Mesh(string name, float[] positions, int[] indices)
	{
		int num = positions.Length / 3;
		if (positions.Length == 0 || positions.Length % 3 != 0 || indices.Length == 0 || indices.Length % 3 != 0)
		{
			throw new InvalidOperationException("static-collider-mesh-invalid: " + name);
		}
		Vector3[] array = new Vector3[num];
		for (int i = 0; i < num; i++)
		{
			float num2 = positions[i * 3];
			float num3 = positions[i * 3 + 1];
			float num4 = positions[i * 3 + 2];
			if (!float.IsFinite(num2) || !float.IsFinite(num3) || !float.IsFinite(num4))
			{
				throw new InvalidOperationException("static-collider-mesh-invalid: " + name);
			}
			array[i] = new Vector3
			{
				x = num2,
				y = num3,
				z = num4
			};
		}
		for (int j = 0; j < indices.Length; j++)
		{
			if ((uint)indices[j] >= (uint)num)
			{
				throw new InvalidOperationException("static-collider-mesh-invalid: " + name);
			}
		}
		Mesh mesh = new Mesh();
		mesh.name = name;
		mesh.indexFormat = ((num > 65535) ? IndexFormat.UInt32 : IndexFormat.UInt16);
		mesh.vertices = array;
		mesh.triangles = indices;
		mesh.RecalculateBounds();
		return mesh;
	}

	public static Mesh? ColliderMesh(Transform node, string name, int vertices)
	{
		MeshCollider component = node.GetComponent<MeshCollider>();
		if (!(component == null))
		{
			return Matching(component.sharedMesh, name, vertices);
		}
		return null;
	}

	private static Mesh? Matching(Mesh? mesh, string name, int vertices)
	{
		if (!(mesh != null) || !(mesh.name == name) || mesh.vertexCount != vertices)
		{
			return null;
		}
		return mesh;
	}
}
