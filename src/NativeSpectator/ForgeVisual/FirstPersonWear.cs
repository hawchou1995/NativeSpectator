using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Player;
using RootMotion.FinalIK;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgeVisual;

public sealed class FirstPersonWear
{
	private readonly GameObject _root;

	private readonly Transform[] _worn;

	private readonly Transform?[] _on;

	private readonly PlayerFPSBody _body;

	private readonly SkinnedMeshRenderer _renderer;

	private readonly Mesh _mesh;

	private readonly List<Material> _materials = new List<Material>();

	private readonly List<Renderer> _hidden = new List<Renderer>();

	private readonly List<bool> _wasOff = new List<bool>();

	private readonly List<GameObject> _arms = new List<GameObject>();

	private readonly BodyParts _hide;

	private bool _active;

	private bool _shown;

	private bool _held;

	private float _retry;

	private readonly FingerSkin.Hand? _fitLeft;

	private readonly FingerSkin.Hand? _fitRight;

	private static readonly List<FirstPersonWear> Worn = new List<FirstPersonWear>();

	private bool RootAlive
	{
		get
		{
			if (_root != null)
			{
				return !_root.WasCollected;
			}
			return false;
		}
	}

	public bool Alive
	{
		get
		{
			if (RootAlive && _body != null)
			{
				return !_body.WasCollected;
			}
			return false;
		}
	}

	public bool Active => _active;

	public int Hidden => _hidden.Count;

	public bool FitsFingers => _fitLeft != null;

	public SkinnedMeshRenderer Renderer => _renderer;

	private FirstPersonWear(GameObject root, Transform[] worn, Transform?[] on, PlayerFPSBody body, SkinnedMeshRenderer renderer, Mesh mesh, BodyParts hide, (float[] Gap, float[] Tip)? fit)
	{
		PlayerFPSBody body2 = body;
		(float[] Gap, float[] Tip) f;
		if (fit.HasValue)
		{
			f = fit.GetValueOrDefault();
			if (body2.m_anim != null && body2.m_anim.isHuman)
			{
				FingerSkin.Hand fitLeft = Hand(0);
				FingerSkin.Hand fitRight = Hand(15);
				_fitLeft = fitLeft;
				_fitRight = fitRight;
			}
		}
		_root = root;
		_worn = worn;
		_on = on;
		_body = body2;
		_renderer = renderer;
		_mesh = mesh;
		_hide = hide;
		foreach (Material material in renderer.materials)
		{
			LitMaterial.SetFirstPerson(material, on: true);
			_materials.Add(material);
		}
		ReadParts();
		FingerSkin.Hand Hand(int first)
		{
			Transform[] array = new Transform[15];
			for (int i = 0; i < 15; i++)
			{
				array[i] = body2.m_anim.GetBoneTransform((HumanBodyBones)(24 + first + i));
			}
			return new FingerSkin.Hand(array, f.Gap[first..(first + 15)], f.Tip[first..(first + 15)]);
		}
	}

	private void ReadParts()
	{
		_arms.Clear();
		_hidden.Clear();
		if (_body.m_gfxArms != null)
		{
			foreach (GameObject gfxArm in _body.m_gfxArms)
			{
				if (gfxArm != null)
				{
					_arms.Add(gfxArm);
				}
			}
		}
		if ((_hide & BodyParts.Torso) != 0)
		{
			Collect(_body.m_gfxTorso);
		}
		if ((_hide & BodyParts.Legs) != 0)
		{
			Collect(_body.m_gfxLegs);
		}
		if ((_hide & BodyParts.Head) != 0)
		{
			Collect(_body.m_gfxHead);
		}
		if ((_hide & BodyParts.Arms) != 0)
		{
			Collect(_body.m_gfxArms);
		}
		_wasOff.Clear();
		for (int i = 0; i < _hidden.Count; i++)
		{
			_wasOff.Add(item: false);
		}
		if (_arms.Count > 0)
		{
			DrawAs(_root, _renderer, _arms[0].GetComponentInChildren<Renderer>(includeInactive: true), _body);
		}
	}

	private static void DrawAs(GameObject root, SkinnedMeshRenderer renderer, Renderer? sample, PlayerFPSBody body)
	{
		renderer.shadowCastingMode = ((sample != null) ? sample.shadowCastingMode : ShadowCastingMode.Off);
		renderer.receiveShadows = sample != null && sample.receiveShadows;
		Models.SetLayer(root.transform, (sample != null) ? sample.gameObject.layer : body.gameObject.layer);
	}

	internal static void SubscribeFit()
	{
		GameHooks.FirstPersonHolderLateUpdate.After(delegate
		{
			FitAll();
		});
	}

	private static void FitAll()
	{
		if (FingerSkin.Off)
		{
			return;
		}
		for (int num = Worn.Count - 1; num >= 0; num--)
		{
			if (Worn[num].Alive && Worn[num]._shown && Worn[num]._fitLeft != null)
			{
				Worn[num]._fitLeft.Fit();
				Worn[num]._fitRight.Fit();
			}
		}
	}

	internal static FirstPersonWear? Build(PlayerAgent agent, ModelHandle look, FirstPersonWearOptions options)
	{
		GameObject gameObject = look.Make(UnityEngine.Vector3.zero, UnityEngine.Quaternion.identity);
		if (gameObject == null)
		{
			return null;
		}
		gameObject.name = "ForgeVisual.Wear." + look.Name;
		return Build(agent, gameObject, options, options.Label ?? look.Name);
	}

	internal static FirstPersonWear? Build(PlayerAgent agent, GameObject root, FirstPersonWearOptions options, string label)
	{
		IReadOnlyList<WearBone> bones = options.Bones;
		PlayerFPSBody playerFPSBody = ((agent.FPItemHolder == null) ? null : agent.FPItemHolder.FPSArms);
		if (bones.Count == 0 || playerFPSBody == null || playerFPSBody.WasCollected)
		{
			Error(label, (bones.Count == 0) ? "lists no bones" : "the player has no first-person body");
			UnityEngine.Object.Destroy(root);
			return null;
		}
		root.SetActive(value: false);
		foreach (Animation componentsInChild in root.GetComponentsInChildren<Animation>(includeInactive: true))
		{
			componentsInChild.enabled = false;
		}
		FirstPersonWear firstPersonWear = null;
		try
		{
			firstPersonWear = Bind(agent, playerFPSBody, root, bones, options, label);
		}
		catch (Exception ex)
		{
			Error(label, "building failed: " + ex);
		}
		if (firstPersonWear == null && root != null && !root.WasCollected)
		{
			UnityEngine.Object.Destroy(root);
		}
		return firstPersonWear;
	}

	private static FirstPersonWear? Bind(PlayerAgent agent, PlayerFPSBody body, GameObject root, IReadOnlyList<WearBone> bones, FirstPersonWearOptions options, string label)
	{
		int count = bones.Count;
		Transform[] array = new Transform[count];
		string text = "";
		for (int i = 0; i < count; i++)
		{
			Transform transform = Models.Find(root.transform, bones[i].Model);
			if (transform == null)
			{
				text = text + ((text.Length > 0) ? ", " : "") + bones[i].Model;
			}
			else
			{
				array[i] = transform;
			}
		}
		if (text.Length > 0)
		{
			Error(label, "the model has no bone " + text);
			return null;
		}
		int[] array2 = new int[count];
		for (int j = 0; j < count; j++)
		{
			array2[j] = -1;
			Transform parent = array[j].parent;
			while (parent != null && array2[j] < 0)
			{
				for (int k = 0; k < count; k++)
				{
					if (k != j && array[k].Pointer == parent.Pointer)
					{
						array2[j] = k;
						break;
					}
				}
				parent = parent.parent;
			}
		}
		Transform[] array3 = new Transform[count];
		string text2 = "";
		for (int l = 0; l < count; l++)
		{
			array3[l] = Resolve(body, bones[l].Body);
			if (array3[l] == null)
			{
				text2 = text2 + ((text2.Length > 0) ? ", " : "") + bones[l].Body;
			}
		}
		if (text2.Length > 0 && options.Descendants)
		{
			Plugin.Notice("visual-first-person-wear-left-out " + label + ": the game's first-person body has no " + text2 + " bone, so those parts are left out (expected with Descendants: the model has more bones than the body)");
		}
		if (text2.Length > 0 && !options.Descendants)
		{
			Error(label, "the game's first-person body has no " + text2 + " bone (its animator " + ((body.m_anim != null && body.m_anim.isHuman) ? "is humanoid" : "has no humanoid avatar") + "); those parts are left out", fatal: false);
		}
		SkinnedMeshRenderer componentInChildren = root.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true);
		Mesh mesh = ((componentInChildren == null) ? null : componentInChildren.sharedMesh);
		if (componentInChildren == null || mesh == null)
		{
			Error(label, "the model has no skinned mesh");
			return null;
		}
		if (!mesh.isReadable)
		{
			Error(label, "the model's mesh is not readable (build its bundle with readable meshes)");
			return null;
		}
		Il2CppReferenceArray<Transform> bones2 = componentInChildren.bones;
		Il2CppStructArray<UnityEngine.Matrix4x4> bindposes = mesh.bindposes;
		if (bindposes == null || bindposes.Length != bones2.Length)
		{
			Error(label, "the model has no bind poses for its bones");
			return null;
		}
		UnityEngine.Matrix4x4 matrix4x = root.transform.worldToLocalMatrix * componentInChildren.transform.localToWorldMatrix;
		RestPose[] array4 = new RestPose[count];
		int[] array5 = new int[count];
		for (int m = 0; m < count; m++)
		{
			int num = -1;
			for (int n = 0; n < bones2.Length; n++)
			{
				if (bones2[n] != null && bones2[n].Pointer == array[m].Pointer)
				{
					num = n;
					break;
				}
			}
			if (num < 0)
			{
				Error(label, "the model's bone " + bones[m].Model + " skins nothing");
				return null;
			}
			array5[m] = num;
			UnityEngine.Matrix4x4 matrix4x2 = matrix4x * bindposes[num].inverse;
			array4[m] = new RestPose(BodyConvert.N(matrix4x2.GetColumn(3)), BodyConvert.N(matrix4x2.rotation), matrix4x2.lossyScale.x);
		}
		RestPose?[] array6 = new RestPose?[count];
		Dictionary<IntPtr, UnityEngine.Matrix4x4> dictionary = BodyConvert.BindRest(body, body.transform);
		string text3 = "";
		for (int num2 = 0; num2 < count; num2++)
		{
			if (!(array3[num2] == null))
			{
				if (!dictionary.TryGetValue(array3[num2].Pointer, out var value))
				{
					text3 = text3 + ((text3.Length > 0) ? ", " : "") + bones[num2].Body;
					array3[num2] = null;
				}
				else
				{
					array6[num2] = new RestPose(BodyConvert.N(value.GetColumn(3)), BodyConvert.N(value.rotation));
				}
			}
		}
		if (text3.Length > 0 && options.Descendants)
		{
			Plugin.Notice("visual-first-person-wear-left-out " + label + ": the game's first-person body has no bind pose for " + text3 + ", so those parts are left out (expected with Descendants)");
		}
		if (text3.Length > 0 && !options.Descendants)
		{
			Error(label, "the game's first-person body has no bind pose for " + text3 + "; those parts are left out", fatal: false);
		}
		System.Numerics.Quaternion[] offset;
		float[] scale;
		string text4 = WearSolver.Solve(bones, array2, array4, array6, out offset, out scale);
		if (text4 != null)
		{
			Error(label, text4);
			return null;
		}
		(float[], float[])? fit = FitFingers(bones, array2, array4, scale, array5, array3, mesh, matrix4x, label);
		bool[] array7 = new bool[count];
		for (int num3 = 0; num3 < count; num3++)
		{
			array7[num3] = array3[num3] != null && bones[num3].Worn;
		}
		bool[] array8 = new bool[count];
		for (int num4 = 0; num4 < count; num4++)
		{
			array8[num4] = !bones[num4].Worn;
		}
		Mesh mesh2 = Cut(mesh, bones2, array, array7, array8, options);
		if (mesh2 == null)
		{
			Error(label, "no triangle of the model is skinned to a worn bone on the game's body");
			return null;
		}
		componentInChildren.sharedMesh = mesh2;
		componentInChildren.updateWhenOffscreen = true;
		Renderer sample = null;
		if (body.m_gfxArms != null)
		{
			foreach (GameObject gfxArm in body.m_gfxArms)
			{
				if (gfxArm != null && (sample = gfxArm.GetComponentInChildren<Renderer>(includeInactive: true)) != null)
				{
					break;
				}
			}
		}
		root.transform.SetParent(body.transform, worldPositionStays: false);
		DrawAs(root, componentInChildren, sample, body);
		root.SetActive(value: true);
		PlayerBackpackManager.SetFPSRendering(root);
		FPS_Content.SetEnabledForGameObject(root, enabled: true);
		root.SetActive(value: false);
		float x = body.transform.lossyScale.x;
		List<Transform> list = new List<Transform>();
		List<Transform> list2 = new List<Transform>();
		for (int num5 = 0; num5 < count; num5++)
		{
			if (array7[num5])
			{
				array[num5].SetParent(array3[num5], worldPositionStays: false);
			}
		}
		for (int num6 = 0; num6 < count; num6++)
		{
			if (array7[num6])
			{
				array[num6].localPosition = UnityEngine.Vector3.zero;
				array[num6].localRotation = BodyConvert.U(offset[num6]);
				array[num6].localScale = UnityEngine.Vector3.one * WearSolver.LocalScale(scale[num6], x, array4[num6].Scale, array3[num6].lossyScale.x);
				list.Add(array[num6]);
				list2.Add(array3[num6]);
			}
		}
		FirstPersonWear firstPersonWear = new FirstPersonWear(root, list.ToArray(), list2.ToArray(), body, componentInChildren, mesh2, options.Hide, fit);
		firstPersonWear.DrawOnce(label);
		return firstPersonWear;
	}

	private static (float[] Gap, float[] Tip)? FitFingers(IReadOnlyList<WearBone> bones, int[] parents, RestPose[] modelRest, float[] scale, int[] skinIndex, Transform?[] on, Mesh source, UnityEngine.Matrix4x4 toRoot, string label)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < bones.Count; i++)
		{
			if (bones[i].Worn && on[i] != null && FingerSkin.Joint(bones[i].Body) >= 0)
			{
				list.Add(i);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		(System.Numerics.Vector3[], int[])? tuple = FingerSkin.Read(source, toRoot, label);
		if (tuple.HasValue)
		{
			(System.Numerics.Vector3[], int[]) valueOrDefault = tuple.GetValueOrDefault();
			int[] array = WearSolver.Children(parents);
			int count = list.Count;
			int[] array2 = new int[count];
			System.Numerics.Vector3[] array3 = new System.Numerics.Vector3[count];
			System.Numerics.Vector3[] array4 = new System.Numerics.Vector3[count];
			System.Numerics.Vector3[] array5 = new System.Numerics.Vector3[count];
			System.Numerics.Vector3[] array6 = array4;
			System.Numerics.Vector3[] array7 = array3;
			int[] array8 = array2;
			for (int j = 0; j < count; j++)
			{
				int num = list[j];
				array8[j] = skinIndex[num];
				array7[j] = modelRest[num].Position;
				array6[j] = ((array[num] >= 0 && FingerSkin.Joint(bones[array[num]].Body) >= 0) ? modelRest[array[num]].Position : FingerSkin.None);
				array5[j] = ((parents[num] >= 0) ? (modelRest[num].Position - modelRest[parents[num]].Position) : System.Numerics.Vector3.Zero);
			}
			float[] array9 = new float[count];
			float[] array10 = new float[count];
			float[] array11 = array9;
			FingerFit.Measure(valueOrDefault.Item1, valueOrDefault.Item2, array8, array7, array6, array5, array11, array10);
			float[] array12 = new float[30];
			bool[] array13 = new bool[30];
			float[] array14 = array12;
			float[] array15 = new float[30];
			float[] array16 = new float[30];
			float[] array17 = new float[30];
			float[] array18 = array16;
			float[] array19 = array15;
			for (int k = 0; k < count; k++)
			{
				int num2 = list[k];
				int num3 = FingerSkin.Joint(bones[num2].Body);
				array13[num3] = true;
				ref float reference = ref array19[num3];
				ref float reference2 = ref array17[num3];
				float num4 = array11[k] * scale[num2];
				float num5 = array10[k] * scale[num2];
				reference = num4;
				reference2 = num5;
				array14[num3] = FingerFit.GloveRatio(num3 % 15, array19[num3]);
			}
			if (!FingerSkin.Say(array14, array13, label))
			{
				return null;
			}
			for (int l = 0; l < 30; l++)
			{
				array18[l] = FingerFit.Gap(l % 15, array19[l], array14[l]);
			}
			return (array18, array17);
		}
		return null;
	}

	public static FirstPersonWear? VisibleArms(PlayerFPSBody body)
	{
		for (int num = Worn.Count - 1; num >= 0; num--)
		{
			FirstPersonWear firstPersonWear = Worn[num];
			if (firstPersonWear.Alive && firstPersonWear._shown && (firstPersonWear._hide & BodyParts.Arms) != 0 && firstPersonWear._body.Pointer == body.Pointer)
			{
				return firstPersonWear;
			}
		}
		return null;
	}

	private void Collect(Il2CppReferenceArray<GameObject>? group)
	{
		if (group == null)
		{
			return;
		}
		foreach (GameObject item in group)
		{
			if (item == null)
			{
				continue;
			}
			foreach (Renderer componentsInChild in item.GetComponentsInChildren<Renderer>(includeInactive: true))
			{
				if (componentsInChild != null)
				{
					_hidden.Add(componentsInChild);
				}
			}
		}
	}

	private void DrawOnce(string label)
	{
		RenderTexture renderTexture = null;
		bool activeSelf = _root.activeSelf;
		try
		{
			renderTexture = RenderTexture.GetTemporary(16, 16, 16);
			_root.SetActive(value: true);
			UnityEngine.Vector3 centre = _renderer.bounds.center;
			OffscreenCamera.Render(renderTexture, delegate(Camera camera)
			{
				camera.cullingMask = 1 << _root.layer;
				camera.nearClipPlane = 0.05f;
				camera.farClipPlane = 20f;
				camera.transform.SetPositionAndRotation(centre - UnityEngine.Vector3.forward * 3f, UnityEngine.Quaternion.LookRotation(UnityEngine.Vector3.forward));
			});
		}
		catch (Exception ex)
		{
			Error(label, "could not be drawn ahead (the first worn frame pays for it): " + ex, fatal: false);
		}
		finally
		{
			if (RootAlive)
			{
				_root.SetActive(activeSelf);
			}
			if (renderTexture != null)
			{
				RenderTexture.ReleaseTemporary(renderTexture);
			}
		}
	}

	public void Activate()
	{
		if (!_active)
		{
			_active = true;
			Hold(hide: true);
			Worn.Add(this);
		}
	}

	public void Deactivate()
	{
		if (_active)
		{
			_active = false;
			_shown = false;
			Hold(hide: false);
			Worn.Remove(this);
			if (RootAlive)
			{
				_root.SetActive(value: false);
			}
		}
	}

	internal static void TickAll()
	{
		for (int num = Worn.Count - 1; num >= 0; num--)
		{
			FirstPersonWear firstPersonWear = Worn[num];
			if (firstPersonWear.Alive)
			{
				firstPersonWear.Follow();
			}
			else
			{
				firstPersonWear._active = (firstPersonWear._shown = false);
				firstPersonWear.Hold(hide: false);
				Worn.RemoveAt(num);
			}
		}
	}

	private void Follow()
	{
		if (_arms.Count == 0 && Scene.Now >= _retry)
		{
			_retry = Scene.Now + 1f;
			Reread();
		}
		for (int i = 0; i < _arms.Count; i++)
		{
			if (_arms[i] == null || _arms[i].WasCollected)
			{
				Reread();
				break;
			}
		}
		for (int j = 0; j < _hidden.Count; j++)
		{
			Renderer renderer = _hidden[j];
			if (renderer != null && !renderer.WasCollected && !renderer.forceRenderingOff)
			{
				renderer.forceRenderingOff = true;
			}
		}
		bool flag = false;
		for (int k = 0; k < _arms.Count; k++)
		{
			if (_arms[k] != null && !_arms[k].WasCollected && _arms[k].activeSelf)
			{
				flag = true;
				break;
			}
		}
		if (flag != _shown)
		{
			_shown = flag;
			_root.SetActive(flag);
		}
	}

	public void SetColor(string property, Color colour)
	{
		foreach (Material material in _materials)
		{
			if (material != null && !material.WasCollected && material.HasProperty(property))
			{
				material.SetColor(property, colour);
			}
		}
	}

	private void Reread()
	{
		bool held = _held;
		Hold(hide: false);
		ReadParts();
		Hold(held);
	}

	private void Hold(bool hide)
	{
		if (_held == hide)
		{
			return;
		}
		_held = hide;
		for (int i = 0; i < _hidden.Count; i++)
		{
			Renderer renderer = _hidden[i];
			if (!(renderer == null) && !renderer.WasCollected)
			{
				if (hide)
				{
					_wasOff[i] = HeldOff.IsOff(renderer);
					HeldOff.SetUnder(renderer, off: true);
				}
				else
				{
					HeldOff.SetUnder(renderer, _wasOff[i]);
				}
			}
		}
	}

	public void Destroy()
	{
		_active = false;
		Worn.Remove(this);
		Hold(hide: false);
		_hidden.Clear();
		for (int i = 0; i < _worn.Length; i++)
		{
			Transform transform = _worn[i];
			Transform transform2 = _on[i];
			if (transform != null && !transform.WasCollected && transform2 != null && !transform2.WasCollected && transform.parent != null && transform.parent.Pointer == transform2.Pointer)
			{
				UnityEngine.Object.Destroy(transform.gameObject);
			}
		}
		foreach (Material material in _materials)
		{
			if (material != null && !material.WasCollected)
			{
				UnityEngine.Object.Destroy(material);
			}
		}
		_materials.Clear();
		if (_mesh != null && !_mesh.WasCollected)
		{
			UnityEngine.Object.Destroy(_mesh);
		}
		if (RootAlive)
		{
			UnityEngine.Object.Destroy(_root);
		}
	}

	internal static Transform? Resolve(PlayerFPSBody body, BodyBone bone)
	{
		switch (bone)
		{
		case BodyBone.LeftUpperArm:
			return Limb(body.m_leftHandIK, 1);
		case BodyBone.LeftLowerArm:
			return Limb(body.m_leftHandIK, 2);
		case BodyBone.LeftHand:
			return Limb(body.m_leftHandIK, 3);
		case BodyBone.RightUpperArm:
			return Limb(body.m_rightHandIK, 1);
		case BodyBone.RightLowerArm:
			return Limb(body.m_rightHandIK, 2);
		case BodyBone.RightHand:
			return Limb(body.m_rightHandIK, 3);
		default:
		{
			Animator anim = body.m_anim;
			if (anim == null || !anim.isHuman)
			{
				return null;
			}
			return anim.GetBoneTransform((HumanBodyBones)bone);
		}
		}
	}

	private static Transform? Limb(LimbIK? ik, int index)
	{
		IKSolverLimb iKSolverLimb = ((ik == null) ? null : ik.solver);
		if (iKSolverLimb == null)
		{
			return null;
		}
		return ((IKSolver.Point)(index switch
		{
			2 => iKSolverLimb.bone2,
			1 => iKSolverLimb.bone1,
			_ => iKSolverLimb.bone3,
		}))?.transform;
	}

	private static Mesh? Cut(Mesh source, Il2CppReferenceArray<Transform> skin, Transform[] model, bool[] worn, bool[] alignOnly, FirstPersonWearOptions options)
	{
		IReadOnlyCollection<string> followParent = options.FollowParent;
		HashSet<string> follow = ((followParent != null && followParent.Count > 0) ? new HashSet<string>(followParent, StringComparer.Ordinal) : null);
		Dictionary<IntPtr, int> listed = new Dictionary<IntPtr, int>(model.Length);
		for (int i = 0; i < model.Length; i++)
		{
			listed[model[i].Pointer] = i;
		}
		Transform[] array = new Transform[skin.Length];
		for (int j = 0; j < skin.Length; j++)
		{
			array[j] = skin[j];
		}
		int value;
		bool[] kept = MeshCut.KeptBones(array, (Transform bone) => (follow == null || !(bone.parent != null) || !follow.Contains(bone.name)) ? bone : bone.parent, (Transform t) => t.parent, (Transform t) => (!listed.TryGetValue(t.Pointer, out value)) ? (-1) : value, worn, alignOnly, options.Descendants);
		BoneWeight[] array2 = Il2CppArrays.ToManaged(source.boneWeights);
		Weights4[] array3 = new Weights4[array2.Length];
		for (int k = 0; k < array2.Length; k++)
		{
			BoneWeight boneWeight = array2[k];
			array3[k] = new Weights4
			{
				I0 = boneWeight.boneIndex0,
				I1 = boneWeight.boneIndex1,
				I2 = boneWeight.boneIndex2,
				I3 = boneWeight.boneIndex3,
				W0 = boneWeight.weight0,
				W1 = boneWeight.weight1,
				W2 = boneWeight.weight2,
				W3 = boneWeight.weight3
			};
		}
		bool[] array4 = MeshCut.KeepVertices(array3, kept);
		Mesh mesh = UnityEngine.Object.Instantiate(source);
		mesh.name = source.name + ".worn";
		bool flag = false;
		for (int l = 0; l < source.subMeshCount; l++)
		{
			int[] array5 = ((options.LeaveOut != null && options.LeaveOut.Contains(l)) ? Array.Empty<int>() : MeshCut.KeepTriangles(Il2CppArrays.ToManaged(source.GetTriangles(l)), array4));
			flag |= array5.Length != 0;
			mesh.SetTriangles(Il2CppArrays.ToGame(array5), l, calculateBounds: true);
		}
		if (!flag)
		{
			UnityEngine.Object.Destroy(mesh);
			return null;
		}
		for (int m = 0; m < array2.Length; m++)
		{
			if (array4[m])
			{
				BoneWeight boneWeight2 = array2[m];
				boneWeight2.weight0 = array3[m].W0;
				boneWeight2.weight1 = array3[m].W1;
				boneWeight2.weight2 = array3[m].W2;
				boneWeight2.weight3 = array3[m].W3;
				array2[m] = boneWeight2;
			}
		}
		mesh.boneWeights = Il2CppArrays.ToGame(array2);
		return mesh;
	}

	private static void Error(string label, string why, bool fatal = true)
	{
		Plugin.Logger.ErrorOnce("visual-first-person-wear-games-own-body", "ForgeVisual first-person wear " + label + ": " + why + (fatal ? "; the game's own body stays." : "."));
	}
}
