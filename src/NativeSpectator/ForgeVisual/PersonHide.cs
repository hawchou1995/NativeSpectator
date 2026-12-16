using System;
using System.Collections.Generic;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class PersonHide : IDisposable
{
	private const float RefreshSeconds = 0.5f;

	private readonly PlayerAgent? _agent;

	private readonly string _label;

	private readonly PersonHideOptions _options;

	private readonly List<Renderer> _held = new List<Renderer>();

	private readonly HashSet<IntPtr> _seen = new HashSet<IntPtr>();

	private readonly List<Transform> _items = new List<Transform>();

	private readonly Transform? _third;

	private readonly Transform? _first;

	private readonly Transform? _reported;

	private readonly IntPtr _lookBody;

	private readonly List<Transform> _looks = new List<Transform>();

	private float _next;

	private readonly PlayerSyncModelData? _model;

	private readonly Renderer[] _ghosts = Array.Empty<Renderer>();

	private readonly List<(GameObject Node, SkinnedMeshRenderer Renderer)> _lookGhosts = new List<(GameObject, SkinnedMeshRenderer)>();

	private Material? _ghostMaterial;

	private bool _ghostOn;

	private bool _ghostMissing;

	public bool Active { get; private set; }

	internal PlayerAgent? Agent => _agent;

	internal PersonHideOptions Options => _options;

	internal bool Switched { get; }

	internal string Label => _label;

	internal PersonHide(PlayerAgent? agent, Transform? body, string label, PersonHideOptions options)
	{
		_agent = agent;
		_label = label;
		_options = options;
		bool flag = agent != null && agent.IsLocallyOwned;
		if (options.ThirdPerson)
		{
			_third = ((agent == null) ? body : ((!flag) ? agent.transform : agent.PlayerSyncModel?.transform));
		}
		if (options.FirstPerson && flag)
		{
			_first = agent.FPItemHolder?.transform;
		}
		if (options.ThirdPerson && !options.Look && agent != null)
		{
			Animator animatorBody = agent.AnimatorBody;
			if ((object)animatorBody != null)
			{
				_lookBody = animatorBody.Pointer;
			}
		}
		_reported = ((agent != null && _third != null) ? agent.transform : (_third ?? _first));
		Switched = options.ThirdPerson && agent != null && !flag;
		Active = true;
		if (!options.ThirdPerson)
		{
			return;
		}
		_model = ((agent != null) ? agent.PlayerSyncModel : ((body != null) ? body.GetComponentInParent<PlayerSyncModelData>() : null));
		Il2CppReferenceArray<Renderer> il2CppReferenceArray = ((_model != null) ? _model.m_ghostRenderers : null);
		if (il2CppReferenceArray != null && il2CppReferenceArray.Length != 0)
		{
			_ghosts = new Renderer[il2CppReferenceArray.Length];
			for (int i = 0; i < _ghosts.Length; i++)
			{
				_ghosts[i] = il2CppReferenceArray[i];
			}
			if (options.Look)
			{
				LookGhosts((agent != null) ? agent.transform : body, (_ghosts[0] != null) ? _ghosts[0].gameObject.layer : (-1));
			}
		}
	}

	private void LookGhosts(Transform root, int layer)
	{
		foreach (SkinnedMeshRenderer componentsInChild in root.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true))
		{
			if (!(componentsInChild == null) && PlayerLooks.Worn(componentsInChild.transform))
			{
				GameObject gameObject = new GameObject("ForgeVisual.LookGhost");
				gameObject.layer = ((layer >= 0) ? layer : componentsInChild.gameObject.layer);
				gameObject.transform.SetParent(componentsInChild.transform, worldPositionStays: false);
				SkinnedMeshRenderer skinnedMeshRenderer = gameObject.AddComponent<SkinnedMeshRenderer>();
				skinnedMeshRenderer.sharedMesh = componentsInChild.sharedMesh;
				skinnedMeshRenderer.bones = componentsInChild.bones;
				skinnedMeshRenderer.rootBone = componentsInChild.rootBone;
				skinnedMeshRenderer.localBounds = componentsInChild.localBounds;
				skinnedMeshRenderer.sharedMaterials = componentsInChild.sharedMaterials;
				skinnedMeshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				skinnedMeshRenderer.receiveShadows = false;
				skinnedMeshRenderer.enabled = false;
				_lookGhosts.Add((gameObject, skinnedMeshRenderer));
			}
		}
	}

	internal void Ghost()
	{
		if (_lookGhosts.Count == 0 || _model == null || _model.WasCollected)
		{
			return;
		}
		bool flag = _model.m_ghostEnabled;
		if (!flag)
		{
			_ghostMissing = false;
		}
		else if (_ghostMissing)
		{
			flag = false;
		}
		else if (!_ghostOn || _ghostMaterial == null)
		{
			flag = Dress();
		}
		if (flag == _ghostOn)
		{
			return;
		}
		_ghostOn = flag;
		foreach (var lookGhost in _lookGhosts)
		{
			SkinnedMeshRenderer item = lookGhost.Renderer;
			if (item != null && !item.WasCollected)
			{
				item.enabled = flag;
			}
		}
	}

	private bool Dress()
	{
		Material ghostMaterial = _model.m_ghostMaterial;
		if (ghostMaterial == null)
		{
			_ghostMissing = true;
			Plugin.Logger.ErrorOnce("person-ghost-material-missing", "The game shows the ghost of a person " + _label + " holds but has no ghost material for it; the look's ghost is not drawn.");
			return false;
		}
		_ghostMaterial = ghostMaterial;
		foreach (var lookGhost in _lookGhosts)
		{
			SkinnedMeshRenderer item = lookGhost.Renderer;
			if (!(item == null) && !item.WasCollected)
			{
				Il2CppReferenceArray<Material> sharedMaterials = item.sharedMaterials;
				for (int i = 0; i < sharedMaterials.Length; i++)
				{
					sharedMaterials[i] = ghostMaterial;
				}
				item.sharedMaterials = sharedMaterials;
			}
		}
		return true;
	}

	private void DropLookGhosts()
	{
		foreach (var lookGhost in _lookGhosts)
		{
			GameObject item = lookGhost.Node;
			if (item != null && !item.WasCollected)
			{
				UnityEngine.Object.Destroy(item);
			}
		}
		_lookGhosts.Clear();
	}

	internal void Refresh(float now)
	{
		_next = now + 0.5f;
		PlayerAgent agent = _agent;
		if ((object)agent != null && agent.WasCollected)
		{
			return;
		}
		int count = _held.Count;
		if (_third != null && !_third.WasCollected)
		{
			Take(_third, person: true);
		}
		if (_lookBody != IntPtr.Zero)
		{
			PlayerLooks.HungOn(_lookBody, _looks);
			foreach (Transform look in _looks)
			{
				Take(look, person: true);
			}
		}
		if (_first != null && !_first.WasCollected)
		{
			Take(_first, person: false);
		}
		Renderer[] ghosts = _ghosts;
		foreach (Renderer renderer in ghosts)
		{
			if (renderer != null && !renderer.WasCollected && _seen.Add(renderer.Pointer))
			{
				HeldOff.Hold(renderer);
				_held.Add(renderer);
			}
		}
		if (_held.Count > count && !_options.Look && Recording.Watched)
		{
			ShownModel model = new ShownModel(ShownModelKind.Hidden, 0, null, _reported, _held);
			Recording.Model(in model);
		}
	}

	internal bool Due(float now)
	{
		return now >= _next;
	}

	private void Take(Transform root, bool person)
	{
		_items.Clear();
		if (!_options.Held && person)
		{
			foreach (ItemEquippable componentsInChild in root.GetComponentsInChildren<ItemEquippable>(includeInactive: true))
			{
				if (componentsInChild != null)
				{
					_items.Add(componentsInChild.transform);
				}
			}
		}
		foreach (Renderer componentsInChild2 in root.GetComponentsInChildren<Renderer>(includeInactive: true))
		{
			if (!(componentsInChild2 == null) && _seen.Add(componentsInChild2.Pointer))
			{
				Transform transform = componentsInChild2.transform;
				if (Holds(transform) || (_options.Keep != null && _options.Keep(componentsInChild2)) || (_options.Look && PlayerLooks.Worn(transform)))
				{
					_seen.Remove(componentsInChild2.Pointer);
					continue;
				}
				HeldOff.Hold(componentsInChild2);
				_held.Add(componentsInChild2);
			}
		}
	}

	private bool Holds(Transform place)
	{
		foreach (Transform item in _items)
		{
			if (place.IsChildOf(item))
			{
				return true;
			}
		}
		return false;
	}

	public void Release()
	{
		if (Active)
		{
			Active = false;
			Persons.Remove(this);
			if (_held.Count > 0 && !_options.Look && Recording.Watched)
			{
				ShownModel model = new ShownModel(ShownModelKind.Shown, 0, null, null, _held);
				Recording.Model(in model);
			}
			HeldOff.ReleaseAll(_held);
			_seen.Clear();
			DropLookGhosts();
		}
	}

	public void Dispose()
	{
		Release();
	}

	internal void Forget()
	{
		Active = false;
		_held.Clear();
		_seen.Clear();
		DropLookGhosts();
	}
}
