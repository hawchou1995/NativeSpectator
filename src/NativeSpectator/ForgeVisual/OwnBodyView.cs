using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class OwnBodyView : IDisposable
{
	private readonly Transform? _body;

	private readonly Vector3 _bodyScale;

	private readonly Animator? _animator;

	private readonly Transform? _root;

	private readonly Vector3 _rootAt;

	private readonly bool _rootMotion;

	private const string RigEffect = "FX_";

	private readonly List<(Renderer Renderer, ShadowCastingMode Mode, int Layer, bool Off, bool Enabled)> _drawn = new List<(Renderer, ShadowCastingMode, int, bool, bool)>();

	private readonly List<(GameObject Part, bool Active)> _parts = new List<(GameObject, bool)>();

	private readonly List<Renderer> _first = new List<Renderer>();

	private bool _showing;

	private bool _whole;

	internal OwnBodyView(PlayerAgent agent, OwnBodyOptions options)
	{
		PlayerSyncModelData playerSyncModel = agent.PlayerSyncModel;
		int mask = ((options.Camera != null && !options.Camera.WasCollected) ? options.Camera.cullingMask : (-1));
		if (playerSyncModel != null)
		{
			HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
			Il2CppReferenceArray<GameObject> gfxHead = playerSyncModel.m_gfxHead;
			if (gfxHead != null)
			{
				foreach (GameObject item in gfxHead)
				{
					if (item == null)
					{
						continue;
					}
					if (options.KeepHead)
					{
						foreach (Renderer componentsInChild in item.GetComponentsInChildren<Renderer>(includeInactive: true))
						{
							hashSet.Add(componentsInChild.Pointer);
						}
					}
					else if (options.HeadAndArms)
					{
						Part(item);
					}
				}
			}
			Il2CppReferenceArray<GameObject> il2CppReferenceArray = (options.HeadAndArms ? playerSyncModel.m_gfxArms : null);
			if (il2CppReferenceArray != null)
			{
				foreach (GameObject item2 in il2CppReferenceArray)
				{
					if (item2 != null)
					{
						Part(item2);
					}
				}
			}
			foreach (Renderer componentsInChild2 in playerSyncModel.GetComponentsInChildren<Renderer>(includeInactive: true))
			{
				if (!hashSet.Contains(componentsInChild2.Pointer))
				{
					Draw(componentsInChild2, options, mask);
				}
			}
		}
		Animator animatorBody = agent.AnimatorBody;
		Transform transform = ((animatorBody != null) ? animatorBody.transform : null);
		if (transform != null && (playerSyncModel == null || !transform.IsChildOf(playerSyncModel.transform)))
		{
			foreach (Renderer componentsInChild3 in animatorBody.GetComponentsInChildren<Renderer>(includeInactive: true))
			{
				if (PlayerLooks.Worn(componentsInChild3.transform))
				{
					Draw(componentsInChild3, options, mask);
				}
			}
		}
		if (transform != null)
		{
			_animator = animatorBody;
			_root = transform;
			_rootAt = transform.localPosition;
			_rootMotion = animatorBody.applyRootMotion;
			animatorBody.applyRootMotion = false;
			Vector3 position = transform.position;
			position.y = agent.Position.y;
			transform.position = position;
		}
		HeldOff.HoldAll(agent.FPItemHolder, _first);
		_whole = options.HeadAndArms;
		if (_whole)
		{
			OwnBodyCut.ShowWhole(whole: true);
		}
		if (options.HeadAndArms && transform != null)
		{
			_body = transform;
			_bodyScale = _body.localScale;
			_body.localScale = new Vector3(1f, 1f, 1f);
		}
		_showing = true;
	}

	private void Draw(Renderer r, OwnBodyOptions options, int mask)
	{
		string name = r.name;
		if (!Skipped(name, options.Skip) && !name.StartsWith("FX_", StringComparison.Ordinal))
		{
			GameObject gameObject = r.gameObject;
			int layer = gameObject.layer;
			_drawn.Add((r, r.shadowCastingMode, layer, HeldOff.IsOff(r), r.enabled));
			r.shadowCastingMode = ShadowCastingMode.On;
			HeldOff.SetUnder(r, off: false);
			r.enabled = true;
			if ((mask & (1 << layer)) == 0)
			{
				gameObject.layer = 0;
			}
		}
	}

	private void Part(GameObject part)
	{
		_parts.Add((part, part.activeSelf));
		part.SetActive(value: true);
	}

	private static bool Skipped(string name, IReadOnlyList<string>? skip)
	{
		if (skip == null)
		{
			return false;
		}
		foreach (string item in skip)
		{
			if (name.IndexOf(item, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	public void Dispose()
	{
		if (!_showing)
		{
			return;
		}
		_showing = false;
		if (_body != null && !_body.WasCollected)
		{
			_body.localScale = _bodyScale;
		}
		if (_root != null && !_root.WasCollected)
		{
			_root.localPosition = _rootAt;
		}
		if (_animator != null && !_animator.WasCollected)
		{
			_animator.applyRootMotion = _rootMotion;
		}
		foreach (var (renderer, shadowCastingMode, layer, off, enabled) in _drawn)
		{
			if (!(renderer == null) && !renderer.WasCollected)
			{
				renderer.shadowCastingMode = shadowCastingMode;
				renderer.gameObject.layer = layer;
				HeldOff.SetUnder(renderer, off);
				renderer.enabled = enabled;
			}
		}
		foreach (var (gameObject, active) in _parts)
		{
			if (gameObject != null && !gameObject.WasCollected)
			{
				gameObject.SetActive(active);
			}
		}
		HeldOff.ReleaseAll(_first);
		if (_whole)
		{
			OwnBodyCut.ShowWhole(whole: false);
		}
	}
}
