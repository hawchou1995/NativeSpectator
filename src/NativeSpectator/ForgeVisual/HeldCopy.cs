using System;
using System.Collections.Generic;
using System.Numerics;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

internal sealed class HeldCopy
{
	private readonly GameObject? _root;

	private readonly Renderer[] _renderers;

	private readonly Mesh[] _baked;

	private readonly UnityEngine.Vector3 _muzzle;

	private readonly float _itemScale;

	private bool _shadowOnly;

	internal int SourceId { get; }

	internal GunMount? Mount { get; }

	internal bool Failed => _root == null;

	internal bool Shown
	{
		get
		{
			if (_root != null && !_root.WasCollected)
			{
				return _root.activeSelf;
			}
			return false;
		}
	}

	internal UnityEngine.Vector3 Muzzle => _root.transform.TransformPoint(_muzzle);

	private HeldCopy(int sourceId, GunMount? mount, GameObject? root, Renderer[] renderers, Mesh[] baked, UnityEngine.Vector3 muzzle, float itemScale)
	{
		SourceId = sourceId;
		Mount = mount;
		_root = root;
		_renderers = renderers;
		_baked = baked;
		_muzzle = muzzle;
		_itemScale = itemScale;
	}

	internal static HeldCopy? Build(ItemEquippable item, GunMount? mount, int layer, bool thirdPerson, string label)
	{
		string name = item.name;
		GameObject gameObject = null;
		try
		{
			if (item.GearPartHolder != null && !item.m_gearSpawnComplete)
			{
				return null;
			}
			Transform transform = item.transform;
			UnityEngine.Matrix4x4 worldToLocalMatrix = transform.worldToLocalMatrix;
			List<(Renderer, SkinnedMeshRenderer, Mesh)> list = new List<(Renderer, SkinnedMeshRenderer, Mesh)>();
			foreach (Renderer componentsInChild in item.GetComponentsInChildren<Renderer>(includeInactive: true))
			{
				if (componentsInChild == null || (mount != null && mount.IsHiddenPart(componentsInChild.transform)))
				{
					continue;
				}
				SkinnedMeshRenderer skinnedMeshRenderer = componentsInChild.TryCast<SkinnedMeshRenderer>();
				if (skinnedMeshRenderer != null)
				{
					if (skinnedMeshRenderer.sharedMesh != null)
					{
						list.Add((componentsInChild, skinnedMeshRenderer, null));
					}
				}
				else if (!(componentsInChild.TryCast<MeshRenderer>() == null))
				{
					MeshFilter component = componentsInChild.GetComponent<MeshFilter>();
					if (component != null && component.sharedMesh != null)
					{
						list.Add((componentsInChild, null, component.sharedMesh));
					}
				}
			}
			if (list.Count == 0)
			{
				Plugin.Logger.ErrorOnce("visual-held-copy-item-has-no-mesh", "ForgeVisual held copy " + label + ": the item " + name + " has no mesh to copy; the hand holds nothing.");
				return Failure(item, mount);
			}
			List<Renderer> list2 = new List<Renderer>();
			List<Mesh> list3 = new List<Mesh>();
			gameObject = new GameObject("ForgeVisual.HeldItem");
			gameObject.layer = layer;
			gameObject.SetActive(value: false);
			MaterialPropertyBlock materialPropertyBlock = new MaterialPropertyBlock();
			foreach (var item2 in list)
			{
				var (renderer, skinnedMeshRenderer2, mesh) = item2;
				if (skinnedMeshRenderer2 != null)
				{
					mesh = new Mesh();
					skinnedMeshRenderer2.BakeMesh(mesh);
					list3.Add(mesh);
				}
				UnityEngine.Matrix4x4 matrix4x = worldToLocalMatrix * renderer.transform.localToWorldMatrix;
				GameObject obj = new GameObject(renderer.gameObject.name)
				{
					layer = layer
				};
				Transform transform2 = obj.transform;
				transform2.SetParent(gameObject.transform, worldPositionStays: false);
				transform2.localPosition = matrix4x.GetColumn(3);
				UnityEngine.Vector3 vector = matrix4x.GetColumn(0);
				UnityEngine.Vector3 upwards = matrix4x.GetColumn(1);
				UnityEngine.Vector3 forward = matrix4x.GetColumn(2);
				transform2.localRotation = UnityEngine.Quaternion.LookRotation(forward, upwards);
				transform2.localScale = ((skinnedMeshRenderer2 != null) ? UnityEngine.Vector3.one : new UnityEngine.Vector3(vector.magnitude, upwards.magnitude, forward.magnitude));
				obj.AddComponent<MeshFilter>().sharedMesh = mesh;
				MeshRenderer meshRenderer = obj.AddComponent<MeshRenderer>();
				Il2CppReferenceArray<Material> sharedMaterials = renderer.sharedMaterials;
				for (int i = 0; i < sharedMaterials.Length; i++)
				{
					if (sharedMaterials[i] != null)
					{
						sharedMaterials[i] = LitMaterial.ForWorld(sharedMaterials[i]);
					}
				}
				meshRenderer.sharedMaterials = sharedMaterials;
				renderer.GetPropertyBlock(materialPropertyBlock);
				meshRenderer.SetPropertyBlock(materialPropertyBlock);
				list2.Add(meshRenderer);
			}
			Transform muzzleAlign = item.MuzzleAlign;
			UnityEngine.Vector3 muzzle = ((muzzleAlign != null && !muzzleAlign.WasCollected) ? transform.InverseTransformPoint(muzzleAlign.position) : (UnityEngine.Vector3.forward * 0.5f));
			return new HeldCopy(item.GetInstanceID(), mount, gameObject, list2.ToArray(), list3.ToArray(), muzzle, thirdPerson ? transform.lossyScale.x : 1f);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-held-copy-copying-item-failed-hand", "ForgeVisual held copy " + label + ": copying the item " + name + " failed; the hand holds nothing: " + ex);
			if (gameObject != null && !gameObject.WasCollected)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			return Failure(item, mount);
		}
	}

	private static HeldCopy Failure(ItemEquippable item, GunMount? mount)
	{
		return new HeldCopy(item.GetInstanceID(), mount, null, Array.Empty<Renderer>(), Array.Empty<Mesh>(), UnityEngine.Vector3.zero, 1f);
	}

	internal void Resize(float scale)
	{
		if (_root != null && !_root.WasCollected)
		{
			_root.transform.localScale = UnityEngine.Vector3.one * (_itemScale * scale);
		}
	}

	internal void Place(bool carried, UnityEngine.Quaternion turn, Transform source, Transform bodyHand, Transform modelHand, float scale)
	{
		if (!(_root == null) && !_root.WasCollected)
		{
			System.Numerics.Vector3 vector = BodyConvert.N(modelHand.position);
			System.Numerics.Vector3 v = HeldPlacement.Position(carried ? System.Numerics.Quaternion.Identity : BodyConvert.N(turn), BodyConvert.N(source.position), carried ? vector : BodyConvert.N(bodyHand.position), vector, scale);
			UnityEngine.Quaternion rotation = source.rotation;
			_root.transform.SetPositionAndRotation(BodyConvert.U(v), carried ? rotation : (turn * rotation));
		}
	}

	internal void Show(bool on)
	{
		if (_root != null && !_root.WasCollected && _root.activeSelf != on)
		{
			_root.SetActive(on);
		}
	}

	internal void ShadowOnly(bool on)
	{
		if (on == _shadowOnly)
		{
			return;
		}
		_shadowOnly = on;
		for (int i = 0; i < _renderers.Length; i++)
		{
			if (_renderers[i] != null && !_renderers[i].WasCollected)
			{
				SurfaceLook.SetShadowOnly(_renderers[i], on);
			}
		}
	}

	internal void Destroy()
	{
		if (_root != null && !_root.WasCollected)
		{
			UnityEngine.Object.Destroy(_root);
		}
		for (int i = 0; i < _baked.Length; i++)
		{
			if (_baked[i] != null && !_baked[i].WasCollected)
			{
				UnityEngine.Object.Destroy(_baked[i]);
			}
		}
	}
}
