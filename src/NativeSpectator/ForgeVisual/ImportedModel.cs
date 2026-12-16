using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public sealed class ImportedModel
{
	private readonly Mesh _mesh;

	private readonly Material[] _slots;

	private readonly Matrix4x4[]? _rest;

	private readonly List<GameObject> _spawned = new List<GameObject>();

	public bool Skinned => _rest != null;

	public ImportedModelDescriptor Descriptor { get; }

	public Mesh Mesh => _mesh;

	public IReadOnlyList<Material> Materials => _slots;

	public IReadOnlyList<Mesh> CollisionMeshes { get; }

	public IReadOnlyList<ImportedModelPart> FacingParts { get; }

	internal List<Object> Owned { get; }

	internal ImportedModel(ImportedModelDescriptor descriptor, Mesh mesh, Material[] slots, List<Object> owned, Matrix4x4[]? rest, Mesh[] collision, ImportedModelPart[] facing)
	{
		Descriptor = descriptor;
		CollisionMeshes = collision;
		FacingParts = facing;
		_mesh = mesh;
		_slots = slots;
		_rest = rest;
		Owned = owned;
	}

	public GameObject Spawn(Transform? parent = null, string? name = null)
	{
		GameObject gameObject = new GameObject(name ?? ("Imported " + Descriptor.MeshSha256.Substring(0, 8)));
		if (parent != null)
		{
			gameObject.transform.SetParent(parent, worldPositionStays: false);
		}
		if (_rest == null)
		{
			gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
			gameObject.AddComponent<MeshRenderer>().sharedMaterials = new Il2CppReferenceArray<Material>(_slots);
			foreach (ImportedModelPart facingPart in FacingParts)
			{
				GameObject gameObject2 = new GameObject(gameObject.name + " facing");
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = facingPart.Pivot;
				gameObject2.transform.localRotation = facingPart.Stand;
				gameObject2.AddComponent<MeshFilter>().sharedMesh = facingPart.Mesh;
				gameObject2.AddComponent<MeshRenderer>().sharedMaterials = new Il2CppReferenceArray<Material>(facingPart.Slots);
				CameraFacing.Follow(gameObject2.transform, Facing.YawToCamera);
			}
		}
		else
		{
			IReadOnlyList<ImportedBone> bones = Descriptor.Bones;
			Transform[] array = new Transform[bones.Count];
			for (int i = 0; i < array.Length; i++)
			{
				Transform transform = new GameObject(bones[i].Name).transform;
				int parent2 = bones[i].Parent;
				transform.SetParent((parent2 < 0) ? gameObject.transform : array[parent2], worldPositionStays: false);
				Matrix4x4 matrix4x = ((parent2 < 0) ? _rest[i] : (_rest[parent2].inverse * _rest[i]));
				transform.localPosition = matrix4x.GetColumn(3);
				transform.localRotation = matrix4x.rotation;
				transform.localScale = matrix4x.lossyScale;
				array[i] = transform;
			}
			SkinnedMeshRenderer skinnedMeshRenderer = gameObject.AddComponent<SkinnedMeshRenderer>();
			skinnedMeshRenderer.sharedMesh = _mesh;
			skinnedMeshRenderer.bones = new Il2CppReferenceArray<Transform>(array);
			skinnedMeshRenderer.rootBone = array[0];
			skinnedMeshRenderer.sharedMaterials = new Il2CppReferenceArray<Material>(_slots);
		}
		_spawned.RemoveAll((GameObject s) => s == null || s.WasCollected);
		_spawned.Add(gameObject);
		return gameObject;
	}

	internal void DestroySpawned()
	{
		foreach (GameObject item in _spawned)
		{
			if (item != null && !item.WasCollected)
			{
				Object.Destroy(item);
			}
		}
		_spawned.Clear();
	}
}
