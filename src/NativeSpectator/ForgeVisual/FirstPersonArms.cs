using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class FirstPersonArms
{
	private static readonly Vector3 ShouldersFromEye = new Vector3(0f, -0.17f, -0.05f);

	private const float ViewDegrees = 45f;

	private static readonly List<FirstPersonArms> Active = new List<FirstPersonArms>();

	private readonly PlayerAgent _agent;

	private readonly GameObject _root;

	private readonly Camera? _itemCamera;

	private readonly Vector3 _place;

	private readonly List<Renderer> _heldOff = new List<Renderer>();

	private JointTrack _track;

	private bool _showing;

	public bool Alive
	{
		get
		{
			if (_root != null && !_root.WasCollected && _agent != null)
			{
				return !_agent.WasCollected;
			}
			return false;
		}
	}

	public JointPlayer Player { get; }

	public string Source { get; }

	public IReadOnlyList<string> Meshes { get; }

	private FirstPersonArms(PlayerAgent agent, GameObject root, JointPlayer player, string source, string[] meshes)
	{
		_agent = agent;
		_root = root;
		_itemCamera = agent.FPItemHolder.m_ItemLayerCamera;
		_place = root.transform.localPosition;
		Player = player;
		Source = source;
		Meshes = meshes;
	}

	public JointTrack Play(JointClip clip, in JointPlayback playback, bool hideHeld)
	{
		if (clip == null)
		{
			throw new ArgumentNullException("clip");
		}
		Stop();
		_root.SetActive(value: true);
		JointMask mask = playback.Mask ?? new JointMask().Add(BodyPart.LeftArm).Add(BodyPart.RightArm);
		JointPlayer player = Player;
		JointPlayback playback2 = new JointPlayback(playback.Start, playback.Loop, mask, playback.Weight, playback.FadeIn, playback.FadeOut);
		_track = player.Play(clip, in playback2);
		_showing = true;
		Active.Add(this);
		if (hideHeld)
		{
			HeldOff.HoldAll(_agent.FPItemHolder, _heldOff);
		}
		return _track;
	}

	public void Stop(float seconds)
	{
		if (_showing && seconds > 0f)
		{
			_track.Stop(seconds);
		}
		else
		{
			Stop();
		}
	}

	public void Stop()
	{
		if (_showing)
		{
			_showing = false;
			Active.Remove(this);
			Player.Stop();
			HeldOff.ReleaseAll(_heldOff);
			if (_root != null && !_root.WasCollected)
			{
				_root.SetActive(value: false);
			}
		}
	}

	internal static void TickAll()
	{
		for (int num = Active.Count - 1; num >= 0; num--)
		{
			FirstPersonArms firstPersonArms = Active[num];
			if (firstPersonArms._root == null || firstPersonArms._root.WasCollected || !firstPersonArms._track.Playing)
			{
				firstPersonArms.Stop();
			}
			else
			{
				firstPersonArms.FitView();
			}
		}
	}

	private void FitView()
	{
		if (!(_itemCamera == null) && !_itemCamera.WasCollected)
		{
			float num = Mathf.Tan(_itemCamera.fieldOfView * 0.5f * ((float)Math.PI / 180f)) / Mathf.Tan((float)Math.PI / 8f);
			Transform transform = _root.transform;
			transform.localScale = new Vector3(num, num, 1f);
			transform.localPosition = new Vector3(_place.x * num, _place.y * num, _place.z);
		}
	}

	internal static void StopAll()
	{
		for (int num = Active.Count - 1; num >= 0; num--)
		{
			Active[num].Stop();
		}
	}

	internal static FirstPersonArms? Build(PlayerAgent agent)
	{
		string text = "first-person arms of player " + agent.Owner?.Lookup;
		FPSCamera fPSCamera = agent.FPSCamera;
		PlayerFPSBody playerFPSBody = ((agent.FPItemHolder == null) ? null : agent.FPItemHolder.FPSArms);
		if (fPSCamera == null || fPSCamera.WasCollected || playerFPSBody == null || playerFPSBody.WasCollected)
		{
			Plugin.Logger.ErrorOnce("visual-player-has-no-first-person-camera", "ForgeVisual " + text + ": the player has no first-person camera or body.");
			return null;
		}
		Renderer renderer = null;
		if (playerFPSBody.m_gfxArms != null)
		{
			foreach (GameObject gfxArm in playerFPSBody.m_gfxArms)
			{
				if (gfxArm != null && (object)renderer == null)
				{
					renderer = gfxArm.GetComponentInChildren<Renderer>(includeInactive: true);
				}
			}
		}
		int layer = ((renderer != null) ? renderer.gameObject.layer : agent.FPItemHolder.gameObject.layer);
		PlayerSyncModelData playerSyncModel = agent.PlayerSyncModel;
		return ((playerSyncModel == null) ? null : Copy(agent, agent.AnimatorBody, playerSyncModel.m_gfxArms, "third-person model", fPSCamera.transform, layer, text)) ?? Failed(text);
	}

	internal static bool Ready(PlayerAgent agent)
	{
		PlayerSyncModelData playerSyncModel = agent.PlayerSyncModel;
		if ((object)playerSyncModel != null)
		{
			return ArmPaths(agent.AnimatorBody, playerSyncModel.m_gfxArms).Count != 0;
		}
		return false;
	}

	private static List<string> ArmPaths(Animator source, Il2CppReferenceArray<GameObject>? parts)
	{
		List<string> list = new List<string>();
		if (source == null || source.WasCollected || parts == null)
		{
			return list;
		}
		foreach (GameObject part in parts)
		{
			if (part == null)
			{
				continue;
			}
			foreach (SkinnedMeshRenderer componentsInChild in part.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true))
			{
				if (componentsInChild.sharedMesh != null)
				{
					string text = PathUnder(source.transform, componentsInChild.transform);
					if (text != null && !list.Contains(text))
					{
						list.Add(text);
					}
				}
			}
		}
		return list;
	}

	private static FirstPersonArms? Failed(string label)
	{
		Plugin.Logger.ErrorOnce("visual-third-person-model-has-no-arm", "ForgeVisual " + label + ": the third-person model has no arm meshes under its animator; no clip shows in first person.");
		return null;
	}

	private static FirstPersonArms? Copy(PlayerAgent agent, Animator source, Il2CppReferenceArray<GameObject>? parts, string name, Transform camera, int layer, string label)
	{
		List<string> list = ArmPaths(source, parts);
		if (list.Count == 0)
		{
			return null;
		}
		GameObject gameObject = new GameObject("ForgeVisual.FirstPersonArms");
		gameObject.SetActive(value: false);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(source.gameObject, gameObject.transform);
		gameObject2.name = "ForgeVisual.FirstPersonArms." + name;
		foreach (Component componentsInChild in gameObject2.GetComponentsInChildren<Component>(includeInactive: true))
		{
			if (!(componentsInChild.TryCast<Transform>() != null) && !(componentsInChild.TryCast<Animator>() != null) && !(componentsInChild.TryCast<SkinnedMeshRenderer>() != null))
			{
				UnityEngine.Object.DestroyImmediate(componentsInChild);
			}
		}
		gameObject2.transform.SetParent(camera, worldPositionStays: false);
		gameObject2.transform.localScale = Vector3.one;
		UnityEngine.Object.Destroy(gameObject);
		gameObject2.SetActive(value: true);
		Animator component = gameObject2.GetComponent<Animator>();
		string refusal;
		JointPlayer jointPlayer = JointPlayer.Bind(component, (Transform?[] _) => IkPause.None, label, out refusal, RigShape.Arms);
		component.enabled = false;
		if (jointPlayer == null)
		{
			UnityEngine.Object.Destroy(gameObject2);
			return null;
		}
		Transform transform = gameObject2.transform;
		transform.localRotation = Quaternion.identity;
		transform.localPosition = Vector3.zero;
		Dictionary<IntPtr, Matrix4x4> dictionary = BodyConvert.BindRest(transform, transform);
		foreach (Transform componentsInChild2 in gameObject2.GetComponentsInChildren<Transform>(includeInactive: true))
		{
			if (dictionary.TryGetValue(componentsInChild2.Pointer, out var value))
			{
				componentsInChild2.SetPositionAndRotation(transform.TransformPoint(value.GetColumn(3)), transform.rotation * value.rotation);
			}
		}
		Transform boneTransform = component.GetBoneTransform(HumanBodyBones.LeftUpperArm);
		Transform boneTransform2 = component.GetBoneTransform(HumanBodyBones.RightUpperArm);
		if (boneTransform == null || boneTransform2 == null)
		{
			UnityEngine.Object.Destroy(gameObject2);
			return null;
		}
		transform.position += camera.TransformPoint(ShouldersFromEye) - (boneTransform.position + boneTransform2.position) / 2f;
		HashSet<IntPtr> hashSet = new HashSet<IntPtr>();
		List<string> list2 = new List<string>();
		foreach (string item in list)
		{
			SkinnedMeshRenderer skinnedMeshRenderer = transform.Find(item)?.GetComponent<SkinnedMeshRenderer>();
			if (!(skinnedMeshRenderer == null))
			{
				hashSet.Add(skinnedMeshRenderer.Pointer);
				list2.Add(skinnedMeshRenderer.sharedMesh.name);
				Transform transform2 = skinnedMeshRenderer.transform;
				while (transform2 != transform)
				{
					transform2.gameObject.SetActive(value: true);
					transform2 = transform2.parent;
				}
				skinnedMeshRenderer.enabled = true;
				skinnedMeshRenderer.forceRenderingOff = false;
				skinnedMeshRenderer.updateWhenOffscreen = true;
				skinnedMeshRenderer.shadowCastingMode = ShadowCastingMode.Off;
				skinnedMeshRenderer.receiveShadows = false;
			}
		}
		foreach (SkinnedMeshRenderer componentsInChild3 in gameObject2.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true))
		{
			if (!hashSet.Contains(componentsInChild3.Pointer))
			{
				UnityEngine.Object.DestroyImmediate(componentsInChild3);
			}
		}
		Models.SetLayer(transform, layer);
		PlayerBackpackManager.SetFPSRendering(gameObject2);
		FPS_Content.SetEnabledForGameObject(gameObject2, enabled: true);
		FirstPersonArms result = new FirstPersonArms(agent, gameObject2, jointPlayer, name, list2.ToArray());
		gameObject2.SetActive(value: false);
		return result;
	}

	private static string? PathUnder(Transform root, Transform bone)
	{
		string text = bone.name;
		Transform parent = bone.parent;
		while (parent != null)
		{
			if (parent.Pointer == root.Pointer)
			{
				return text;
			}
			text = parent.name + "/" + text;
			parent = parent.parent;
		}
		return null;
	}
}
