using System;
using System.Collections.Generic;
using System.Numerics;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem;
using Player;
using RootMotion.FinalIK;
using SNetwork;
using UnityEngine;

namespace ForgeVisual;

public sealed class PoseCopy
{
	private readonly Animator? _animator;

	private readonly AnimatorCullingMode _culling;

	private readonly Transform _body;

	private readonly Transform[] _source;

	private readonly PoseTarget _target;

	private readonly System.Numerics.Vector3 _rootRest;

	private readonly float _ratio;

	private readonly PoseReach[] _reach;

	private readonly float[] _limb;

	private readonly int[] _active;

	private readonly UnityEngine.Quaternion[] _turned;

	private int _holding = -1;

	private int _other = -1;

	private IKSolver? _otherSolver;

	private bool _moved;

	private UnityEngine.Vector3 _socketPosition;

	private UnityEngine.Quaternion _socketRotation;

	private PlayerAgent? _agent;

	private System.IntPtr _socketAt;

	private readonly List<Transform> _read = new List<Transform>();

	private readonly List<System.IntPtr> _readAt = new List<System.IntPtr>();

	private static readonly InventorySlot[] Kinds = (InventorySlot[])System.Enum.GetValues(typeof(InventorySlot));

	private System.IntPtr[] _slotAt = System.Array.Empty<System.IntPtr>();

	private int[] _slotLink = System.Array.Empty<int>();

	private UnityEngine.Vector3[] _slotPosition = System.Array.Empty<UnityEngine.Vector3>();

	private UnityEngine.Quaternion[] _slotRotation = System.Array.Empty<UnityEngine.Quaternion>();

	private bool _slotsMoved;

	private float _nextSlots;

	private string _label = "";

	private HeldMirror? _held;

	private float _nextHeld;

	private const float HeldCheck = 0.25f;

	private readonly System.IntPtr _animatorAt;

	private readonly System.IntPtr _bodyAt;

	private readonly System.IntPtr _rootAt;

	private readonly System.IntPtr[] _sourceAt;

	private readonly System.IntPtr[] _boneAt;

	private readonly System.Numerics.Quaternion[] _correctionN;

	private readonly bool _bySight;

	private bool _shown = true;

	private readonly FingerSkin.Hand? _fitLeft;

	private readonly FingerSkin.Hand? _fitRight;

	private const float SlotCheck = 1f;

	private static readonly List<PoseCopy> Carried = new List<PoseCopy>();

	private static readonly List<PoseCopy> Following = new List<PoseCopy>();

	private bool _following;

	private IK[] _solvers = System.Array.Empty<IK>();

	private IKSolver.UpdateDelegate? _solved;

	private int _frame = -1;

	private int _expected;

	private int _done;

	public float Scale { get; }

	public UnityEngine.Quaternion Turn { get; private set; } = UnityEngine.Quaternion.identity;

	public bool CarriesHeld => _moved;

	public PoseTarget Target => _target;

	public HeldMirror? Held => _held;

	private PoseCopy(Transform body, Animator? animator, PoseTarget target, Transform[] source, int[] active, UnityEngine.Quaternion[] correction, System.Numerics.Vector3 rootRest, float ratio, float scale, PoseReach[] reach, float[] limb, bool bySight)
	{
		PoseTarget target2 = target;
		_bySight = bySight && animator != null;
		_limb = limb;
		_active = active;
		_turned = new UnityEngine.Quaternion[source.Length];
		_animator = animator;
		_body = body;
		_target = target2;
		_source = source;
		_animatorAt = animator?.Pointer ?? System.IntPtr.Zero;
		_bodyAt = body.Pointer;
		_rootAt = target2.Root.Pointer;
		_sourceAt = new System.IntPtr[source.Length];
		_boneAt = new System.IntPtr[source.Length];
		_correctionN = new System.Numerics.Quaternion[source.Length];
		int[] array = active;
		foreach (int num in array)
		{
			_sourceAt[num] = source[num].Pointer;
			_boneAt[num] = target2.Bones[num].Pointer;
			_correctionN[num] = BodyConvert.N(correction[num]);
		}
		_rootRest = rootRest;
		_ratio = ratio;
		_reach = reach;
		Scale = scale;
		(float[], float[], int[])? fingers = target2.Fingers;
		(float[] Gap, float[] Tip, int[] Link) fit;
		bool[] copied;
		if (fingers.HasValue)
		{
			fit = fingers.GetValueOrDefault();
			copied = new bool[source.Length];
			array = active;
			foreach (int num2 in array)
			{
				copied[num2] = true;
			}
			FingerSkin.Hand fitLeft = Hand(0);
			FingerSkin.Hand fitRight = Hand(15);
			_fitLeft = fitLeft;
			_fitRight = fitRight;
		}
		if (!(animator == null))
		{
			_culling = animator.cullingMode;
			animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
		}
		FingerSkin.Hand Hand(int first)
		{
			Transform[] array2 = new Transform[15];
			for (int j = 0; j < 15; j++)
			{
				int num3 = j;
				int num4 = fit.Link[first + j];
				array2[num3] = ((num4 >= 0 && copied[num4]) ? target2.Bones[num4] : null);
			}
			return new FingerSkin.Hand(array2, fit.Gap[first..(first + 15)], fit.Tip[first..(first + 15)]);
		}
	}

	public Transform Source(int link)
	{
		return _source[link];
	}

	internal static PoseCopy? Bind(Animator animator, PoseTarget target, IReadOnlyList<PoseReach> reach, string label)
	{
		if (animator == null || animator.WasCollected || !animator.isHuman)
		{
			PoseTarget.Error(label, "the body has no humanoid animator");
			return null;
		}
		IReadOnlyList<PoseLink> links = target.Links;
		string text = PoseSolver.ValidateReach(reach, links.Count);
		if (text != null)
		{
			PoseTarget.Error(label, text);
			return null;
		}
		Transform transform = animator.transform;
		Dictionary<System.IntPtr, UnityEngine.Matrix4x4> rest = BodyConvert.BindRest(animator, transform);
		Transform[] array = new Transform[links.Count];
		UnityEngine.Matrix4x4[] array2 = new UnityEngine.Matrix4x4[links.Count];
		System.Numerics.Vector3?[] array3 = new System.Numerics.Vector3?[links.Count];
		bool[] array4 = (bool[])target.Skipped.Clone();
		string text2 = "";
		for (int i = 0; i < links.Count; i++)
		{
			if (!array4[i] && !Resolve(animator, rest, links[i].Body, links[i].BodyAlt, out array[i], out array2[i]))
			{
				if (links[i].Optional)
				{
					array4[i] = true;
				}
				else
				{
					text2 = text2 + ((text2.Length > 0) ? ", " : "") + links[i].Body;
				}
			}
		}
		if (text2.Length > 0)
		{
			PoseTarget.Error(label, "the body lacks the bones (or their bind poses) " + text2);
			return null;
		}
		for (int j = 0; j < links.Count; j++)
		{
			BodyBone? towardBody = links[j].TowardBody;
			if (towardBody.HasValue)
			{
				BodyBone valueOrDefault = towardBody.GetValueOrDefault();
				if (Resolve(animator, rest, valueOrDefault, links[j].TowardBodyAlt, out Transform _, out UnityEngine.Matrix4x4 pose))
				{
					array3[j] = BodyConvert.N(pose.GetColumn(3));
				}
			}
		}
		PoseCopy? poseCopy = Create(transform, animator, target, array, array2, array3, PoseSolver.Skipped(links, array4), reach, label, bySight: false);
		if (poseCopy != null)
		{
			poseCopy.FindHeld(animator, label);
			return poseCopy;
		}
		return poseCopy;
	}

	private void FindHeld(Animator animator, string label)
	{
		PlayerSyncModelData componentInParent = animator.GetComponentInParent<PlayerSyncModelData>();
		_label = label;
		_agent = animator.GetComponentInParent<PlayerAgent>();
		Transform transform = ((componentInParent != null) ? componentInParent.ItemAlign : null);
		if (transform == null)
		{
			return;
		}
		_socketAt = transform.Pointer;
		if (_target.HoldsIn >= 0 && _target.Bone(_target.HoldsIn) != null)
		{
			PlayerAgent owner = componentInParent.Owner;
			_held = new HeldMirror(owner, (owner == null) ? transform : null, _target.Root.gameObject.layer, label);
		}
		for (int i = 0; i < _reach.Length; i++)
		{
			Transform parent = _source[_reach[i].End];
			if (transform.IsChildOf(parent))
			{
				_holding = i;
			}
		}
		if (_holding < 0)
		{
			return;
		}
		for (int j = 0; j < _reach.Length; j++)
		{
			bool flag = j != _holding;
			if (flag)
			{
				BodyBone body = _target.Links[_reach[j].End].Body;
				bool flag2 = (uint)(body - 17) <= 1u;
				flag = flag2;
			}
			if (flag)
			{
				_other = j;
			}
		}
		if (_other < 0)
		{
			return;
		}
		Transform transform2 = _source[_reach[_other].End];
		IK[] array = BodySolvers(animator);
		for (int k = 0; k < array.Length; k++)
		{
			IKSolver iKSolver = array[k].GetIKSolver();
			Il2CppReferenceArray<IKSolver.Point> il2CppReferenceArray = iKSolver?.GetPoints();
			if (il2CppReferenceArray == null)
			{
				continue;
			}
			foreach (IKSolver.Point item in il2CppReferenceArray)
			{
				Transform transform3 = item?.transform;
				if ((object)transform3 != null && transform3.Pointer == transform2.Pointer)
				{
					_otherSolver = iKSolver;
					return;
				}
			}
		}
	}

	internal static PoseCopy? Bind(Transform body, IReadOnlyList<Transform> bones, IReadOnlyList<UnityEngine.Matrix4x4> rest, Animator? animator, PoseTarget target, string label)
	{
		IReadOnlyList<PoseLink> links = target.Links;
		if (bones.Count != links.Count || rest.Count != links.Count)
		{
			PoseTarget.Error(label, "the body has " + bones.Count + " bones for the " + links.Count + " links");
			return null;
		}
		Transform[] array = new Transform[links.Count];
		UnityEngine.Matrix4x4[] array2 = new UnityEngine.Matrix4x4[links.Count];
		bool[] array3 = (bool[])target.Skipped.Clone();
		for (int i = 0; i < links.Count; i++)
		{
			if (array3[i])
			{
				continue;
			}
			if (bones[i] == null || bones[i].WasCollected)
			{
				if (!links[i].Optional)
				{
					PoseTarget.Error(label, "the body has no bone for " + links[i].Model);
					return null;
				}
				array3[i] = true;
			}
			else
			{
				array[i] = bones[i];
				array2[i] = rest[i];
			}
		}
		return Create(body, animator, target, array, array2, new System.Numerics.Vector3?[links.Count], PoseSolver.Skipped(links, array3), System.Array.Empty<PoseReach>(), label, bySight: true);
	}

	private static PoseCopy? Create(Transform body, Animator? animator, PoseTarget target, Transform[] source, UnityEngine.Matrix4x4[] pose, System.Numerics.Vector3?[] toward, bool[] skip, IReadOnlyList<PoseReach> reach, string label, bool bySight)
	{
		IReadOnlyList<PoseLink> links = target.Links;
		if (!EngineCalls.Prepare(out string why))
		{
			PoseTarget.Error(label, "an engine call is missing (" + why + ")");
			return null;
		}
		System.Numerics.Vector3[] array = new System.Numerics.Vector3[links.Count];
		System.Numerics.Quaternion[] array2 = new System.Numerics.Quaternion[links.Count];
		List<int> list = new List<int>(links.Count);
		for (int i = 0; i < links.Count; i++)
		{
			if (!skip[i])
			{
				list.Add(i);
				array[i] = BodyConvert.N(pose[i].GetColumn(3));
				array2[i] = BodyConvert.N(pose[i].rotation);
			}
		}
		float ratio;
		string text = PoseSolver.Ratio(target.RootRest.Y, array[0].Y, out ratio);
		if (text != null)
		{
			PoseTarget.Error(label, text);
			return null;
		}
		if (ratio <= 0f)
		{
			Plugin.Logger.ErrorOnce("visual-pose-copy-root-does-not-rise", "ForgeVisual pose copy " + label + ": the model's root (hips) rests at " + target.RootRest.Y.ToString("0.###") + " m, on its floor or under it, so there is no height to scale the body's by; the model keeps its rest height and does not rise, sink or sway with the body.");
		}
		System.Numerics.Quaternion[] array3 = PoseSolver.Correct(links, array, array2, toward, target.Unframe);
		UnityEngine.Quaternion[] array4 = new UnityEngine.Quaternion[links.Count];
		for (int j = 0; j < links.Count; j++)
		{
			array4[j] = BodyConvert.U(array3[j]);
		}
		float num = target.Root.lossyScale.y / System.Math.Max(0.0001f, body.lossyScale.y);
		float scale = ((ratio > 0f) ? ratio : 1f) * num;
		List<PoseReach> list2 = PoseSolver.Reachable(reach, skip);
		if (list2.Count < reach.Count)
		{
			string text2 = "";
			foreach (PoseReach item in reach)
			{
				if (skip[item.Upper] || skip[item.Lower] || skip[item.End])
				{
					text2 = text2 + ((text2.Length > 0) ? ", " : "") + links[item.End].Body;
				}
			}
			Plugin.Logger.ErrorOnce("visual-pose-copy-limb-does-not-reach", "ForgeVisual pose copy " + label + ": the limb ending at " + text2 + " lacks a bone on the model or the body, so it is not bent to where the body's ends; its bones only turn as the body's do, and what the body holds in that hand stays at the body's own hand.");
		}
		PoseReach[] array5 = new PoseReach[list2.Count];
		float[] array6 = new float[array5.Length];
		System.Numerics.Vector3[] restAt = target.RestAt;
		for (int k = 0; k < array5.Length; k++)
		{
			PoseReach poseReach = (array5[k] = list2[k]);
			array6[k] = PoseSolver.LimbScale(restAt[poseReach.Upper], restAt[poseReach.Lower], restAt[poseReach.End], array[poseReach.Upper], array[poseReach.Lower], array[poseReach.End], ratio) * num;
		}
		return new PoseCopy(body, animator, target, source, list.ToArray(), array4, array[0], ratio, scale, array5, array6, bySight);
	}

	private static bool Resolve(Animator animator, Dictionary<System.IntPtr, UnityEngine.Matrix4x4> rest, BodyBone first, BodyBone? second, out Transform bone, out UnityEngine.Matrix4x4 pose)
	{
		Transform boneTransform = animator.GetBoneTransform((HumanBodyBones)first);
		if (boneTransform != null && rest.TryGetValue(boneTransform.Pointer, out pose))
		{
			bone = boneTransform;
			return true;
		}
		if (second.HasValue)
		{
			BodyBone valueOrDefault = second.GetValueOrDefault();
			boneTransform = animator.GetBoneTransform((HumanBodyBones)valueOrDefault);
			if (boneTransform != null && rest.TryGetValue(boneTransform.Pointer, out pose))
			{
				bone = boneTransform;
				return true;
			}
		}
		bone = null;
		pose = default(UnityEngine.Matrix4x4);
		return false;
	}

	public bool Apply()
	{
		Transform root = _target.Root;
		if (((object)_animator != null && NativeObjects.GoneAt(_animatorAt)) || NativeObjects.GoneAt(_bodyAt) || NativeObjects.GoneAt(_rootAt))
		{
			return false;
		}
		if (!_shown)
		{
			if (_target.Reported != this && Recording.Watched)
			{
				Report();
			}
			return true;
		}
		System.Numerics.Quaternion quaternion = BodyConvert.N(EngineCalls.Rotation(_rootAt)) * System.Numerics.Quaternion.Inverse(BodyConvert.N(EngineCalls.Rotation(_bodyAt)));
		UnityEngine.Quaternion turn = (Turn = BodyConvert.U(quaternion));
		Transform[] bones = _target.Bones;
		System.Numerics.Vector3 bodyRoot = BodyConvert.N(_body.InverseTransformPoint(_source[0].position));
		bones[0].position = root.TransformPoint(BodyConvert.U(PoseSolver.Root(_target.RootRest, bodyRoot, _rootRest, _ratio)));
		for (int i = 0; i < _active.Length; i++)
		{
			int num = _active[i];
			System.IntPtr intPtr = _sourceAt[num];
			System.IntPtr intPtr2 = _boneAt[num];
			if (NativeObjects.GoneAt(intPtr) || NativeObjects.GoneAt(intPtr2))
			{
				return false;
			}
			EngineCalls.SetRotation(intPtr2, _turned[num] = BodyConvert.U(quaternion * BodyConvert.N(EngineCalls.Rotation(intPtr)) * _correctionN[num]));
		}
		if (_fitLeft != null && !FingerSkin.Off)
		{
			float x = _target.Root.lossyScale.x;
			_fitLeft.Fit(x);
			_fitRight.Fit(x);
		}
		bool flag = false;
		UnityEngine.Vector3 vector = default(UnityEngine.Vector3);
		UnityEngine.Vector3 vector2 = default(UnityEngine.Vector3);
		if (_holding >= 0 && !NativeObjects.GoneAt(_socketAt))
		{
			int end = _reach[_holding].End;
			Reach(_holding, quaternion, default(System.Numerics.Vector3), 0f);
			vector = EngineCalls.Position(_boneAt[end]);
			vector2 = EngineCalls.Position(_sourceAt[end]);
			Carry(vector, vector2, turn);
			flag = true;
		}
		for (int j = 0; j < _reach.Length; j++)
		{
			if (!(j == _holding && flag))
			{
				if (j == _other && flag && _otherSolver != null)
				{
					Reach(j, quaternion, BodyConvert.N(vector) + System.Numerics.Vector3.Transform(BodyConvert.Position(_sourceAt[_reach[j].End]) - BodyConvert.N(vector2), quaternion), System.Math.Clamp(_otherSolver.GetIKPositionWeight(), 0f, 1f));
				}
				else
				{
					Reach(j, quaternion, default(System.Numerics.Vector3), 0f);
				}
			}
		}
		CarrySlots(quaternion);
		PlaceHeld();
		if (_target.Reported != this && Recording.Watched)
		{
			Report();
		}
		return true;
	}

	public void PlaceHeld()
	{
		if (_held != null)
		{
			float unscaledTime = Frame.UnscaledTime;
			if (unscaledTime >= _nextHeld)
			{
				_nextHeld = unscaledTime + 0.25f;
				_held.Refresh();
			}
			_held.Place(this, _source[_target.HoldsIn], _target.Bones[_target.HoldsIn]);
		}
	}

	private void Report()
	{
		_target.Reported?.Unreport();
		_target.Reported = this;
		ShownModel model = new ShownModel(ShownModelKind.Follows, 0, null, _body, _target.Root);
		Recording.Model(in model);
	}

	internal void Unreport()
	{
		if (_target.Reported == this)
		{
			_target.Reported = null;
			if (Recording.Watched)
			{
				ShownModel model = new ShownModel(ShownModelKind.Follows, 0, null, null, _target.Root);
				Recording.Model(in model);
			}
		}
	}

	private void Reach(int i, System.Numerics.Quaternion turn, System.Numerics.Vector3 grip, float weight)
	{
		PoseReach poseReach = _reach[i];
		System.Numerics.Vector3 vector = BodyConvert.Position(_sourceAt[poseReach.Upper]);
		System.Numerics.Vector3 vector2 = BodyConvert.Position(_boneAt[poseReach.Upper]) + System.Numerics.Vector3.Transform(BodyConvert.Position(_sourceAt[poseReach.End]) - vector, turn) * _limb[i];
		if (weight > 0f)
		{
			vector2 = System.Numerics.Vector3.Lerp(vector2, grip, weight);
		}
		LimbReach.Bend(_boneAt[poseReach.Upper], _boneAt[poseReach.Lower], _boneAt[poseReach.End], vector2, System.Numerics.Vector3.Transform(BodyConvert.Position(_sourceAt[poseReach.Lower]) - vector, turn));
		EngineCalls.SetRotation(_boneAt[poseReach.End], _turned[poseReach.End]);
	}

	private void Carry(UnityEngine.Vector3 hand, UnityEngine.Vector3 bodyHand, UnityEngine.Quaternion turn)
	{
		System.IntPtr socketAt = _socketAt;
		if (_moved)
		{
			EngineCalls.SetLocal(socketAt, _socketPosition, _socketRotation);
		}
		else
		{
			EngineCalls.Local(socketAt, out _socketPosition, out _socketRotation);
		}
		UnityEngine.Vector3 vector = EngineCalls.Position(socketAt);
		UnityEngine.Quaternion quaternion = EngineCalls.Rotation(socketAt);
		EngineCalls.SetPosition(socketAt, hand + turn * (vector - bodyHand));
		EngineCalls.SetRotation(socketAt, turn * quaternion);
		if (!_moved && !_slotsMoved)
		{
			Carried.Add(this);
		}
		_moved = true;
	}

	private void CarrySlots(System.Numerics.Quaternion turn)
	{
		if (_slotsMoved)
		{
			PutSlotsBack();
		}
		else
		{
			if (_agent != null && Frame.UnscaledTime >= _nextSlots)
			{
				ReadSlots();
			}
			if (_slotAt.Length == 0)
			{
				return;
			}
			for (int i = 0; i < _slotAt.Length; i++)
			{
				if (_slotLink[i] >= 0 && !NativeObjects.GoneAt(_slotAt[i]))
				{
					EngineCalls.Local(_slotAt[i], out _slotPosition[i], out _slotRotation[i]);
				}
			}
		}
		float scale = Scale;
		for (int j = 0; j < _slotAt.Length; j++)
		{
			int num = _slotLink[j];
			System.IntPtr intPtr = _slotAt[j];
			if (num >= 0 && !NativeObjects.GoneAt(intPtr))
			{
				System.Numerics.Vector3 vector = System.Numerics.Vector3.Transform(BodyConvert.Position(intPtr) - BodyConvert.Position(_sourceAt[num]), turn) * scale;
				EngineCalls.SetPosition(intPtr, BodyConvert.U(BodyConvert.Position(_boneAt[num]) + vector));
				EngineCalls.SetRotation(intPtr, BodyConvert.U(turn * BodyConvert.N(EngineCalls.Rotation(intPtr))));
			}
		}
		if (!_moved && !_slotsMoved)
		{
			Carried.Add(this);
		}
		_slotsMoved = true;
	}

	private void PutSlotsBack()
	{
		for (int i = 0; i < _slotAt.Length; i++)
		{
			if (_slotLink[i] >= 0 && !NativeObjects.GoneAt(_slotAt[i]))
			{
				EngineCalls.SetLocal(_slotAt[i], _slotPosition[i], _slotRotation[i]);
			}
		}
	}

	private void ReadSlots()
	{
		_nextSlots = Frame.UnscaledTime + 1f;
		_read.Clear();
		_readAt.Clear();
		if (NativeObjects.Gone(_agent))
		{
			_agent = null;
		}
		else
		{
			SNet_Player owner = _agent.Owner;
			if ((object)owner != null && PlayerBackpackManager.TryGetBackpack(owner, out var backpack) && backpack != null)
			{
				InventorySlot[] kinds = Kinds;
				foreach (InventorySlot slot in kinds)
				{
					if (!backpack.TryGetBackpackItem(slot, out var backpackItem))
					{
						continue;
					}
					Item item = backpackItem?.Instance;
					if ((object)item == null)
					{
						continue;
					}
					Transform parent = item.transform.parent;
					if ((object)parent != null && !(parent.Pointer == _socketAt) && !_readAt.Contains(parent.Pointer))
					{
						FirstPersonItemHolder fPItemHolder = _agent.FPItemHolder;
						if ((object)fPItemHolder == null || fPItemHolder.WasCollected || !(fPItemHolder != null) || (!(parent.Pointer == fPItemHolder.transform.Pointer) && !parent.IsChildOf(fPItemHolder.transform)))
						{
							_read.Add(parent);
							_readAt.Add(parent.Pointer);
						}
					}
				}
			}
		}
		bool flag = _readAt.Count == _slotAt.Length;
		int num = 0;
		while (flag && num < _readAt.Count)
		{
			flag = _readAt[num] == _slotAt[num];
			num++;
		}
		if (flag)
		{
			return;
		}
		int count = _readAt.Count;
		_slotAt = _readAt.ToArray();
		_slotLink = new int[count];
		_slotPosition = new UnityEngine.Vector3[count];
		_slotRotation = new UnityEngine.Quaternion[count];
		string text = "";
		for (int j = 0; j < count; j++)
		{
			int num2 = Anchor(_read[j]);
			_slotLink[j] = ((num2 < 0) ? (-1) : num2);
			if (num2 == -1 || (num2 == -2 && _agent != null && _read[j].IsChildOf(_agent.transform)))
			{
				text = text + ((text.Length > 0) ? ", " : "") + _read[j].name;
			}
		}
		if (text.Length > 0)
		{
			Plugin.Logger.ErrorOnce("visual-pose-copy-slot-not-carried", "ForgeVisual pose copy " + _label + ": the put-away item slots " + text + " hang on the player under no bone the copy follows, so what is put away there stays where the body carries it.");
		}
	}

	private int Anchor(Transform slot)
	{
		Transform parent = slot.parent;
		while (parent != null)
		{
			if (parent.Pointer == _bodyAt)
			{
				return -1;
			}
			int[] active = _active;
			foreach (int num in active)
			{
				if (_sourceAt[num] == parent.Pointer)
				{
					return num;
				}
			}
			parent = parent.parent;
		}
		return -2;
	}

	internal static void RestoreHeld()
	{
		for (int num = Carried.Count - 1; num >= 0; num--)
		{
			Carried[num].PutBack();
		}
		Carried.Clear();
	}

	private void PutBack()
	{
		if (_slotsMoved)
		{
			_slotsMoved = false;
			PutSlotsBack();
		}
		if (_moved)
		{
			_moved = false;
			if (!NativeObjects.GoneAt(_socketAt))
			{
				EngineCalls.SetLocal(_socketAt, _socketPosition, _socketRotation);
			}
		}
	}

	public void Follow()
	{
		if (_following)
		{
			return;
		}
		_following = true;
		Following.Add(this);
		if (_animator == null)
		{
			return;
		}
		_solvers = BodySolvers(_animator);
		if (_solvers.Length != 0)
		{
			_solved = (System.Action)Solved;
			IK[] solvers = _solvers;
			for (int i = 0; i < solvers.Length; i++)
			{
				IKSolver iKSolver = solvers[i].GetIKSolver();
				IKSolver.UpdateDelegate onPostUpdate = iKSolver.OnPostUpdate;
				iKSolver.OnPostUpdate = ((onPostUpdate == null) ? _solved : Il2CppSystem.Delegate.Combine(onPostUpdate, _solved).Cast<IKSolver.UpdateDelegate>());
			}
		}
	}

	private static IK[] BodySolvers(Animator animator)
	{
		Transform transform = animator.transform;
		List<IK> list = new List<IK>();
		HashSet<System.IntPtr> hashSet = new HashSet<System.IntPtr>();
		PlayerAgent componentInParent = animator.GetComponentInParent<PlayerAgent>();
		Component[] array = new Component[3]
		{
			(transform.parent != null) ? transform.parent : transform,
			componentInParent,
			(componentInParent != null) ? componentInParent.SyncIK : null
		};
		foreach (Component component in array)
		{
			if (component == null || component.WasCollected)
			{
				continue;
			}
			foreach (IK componentsInChild in component.GetComponentsInChildren<IK>(includeInactive: true))
			{
				if (componentsInChild != null && hashSet.Add(componentsInChild.Pointer))
				{
					Transform transform2 = componentsInChild.GetIKSolver()?.GetRoot();
					if ((object)transform2 != null && (transform2 == transform || transform2.IsChildOf(transform) || transform.IsChildOf(transform2)))
					{
						list.Add(componentsInChild);
					}
				}
			}
		}
		return list.ToArray();
	}

	private void Begin(int frame)
	{
		_frame = frame;
		_done = 0;
		_expected = 0;
		bool flag = false;
		IK[] solvers = _solvers;
		foreach (IK iK in solvers)
		{
			if (NativeObjects.Gone(iK))
			{
				flag = true;
			}
			else if (iK.isActiveAndEnabled && iK.GetIKSolver().initiated)
			{
				_expected++;
			}
		}
		if (flag)
		{
			_solvers = System.Array.FindAll(_solvers, (IK ik) => !NativeObjects.Gone(ik));
		}
	}

	private void Solved()
	{
		int count = Frame.Count;
		if (count != _frame)
		{
			Begin(count);
		}
		if (++_done >= _expected && _following)
		{
			int num = Following.IndexOf(this);
			if (num >= 0)
			{
				ApplyFollowing(num);
			}
		}
	}

	internal static void WakeAll()
	{
		for (int i = 0; i < Following.Count; i++)
		{
			if (Following[i]._bySight)
			{
				Following[i].Wake();
			}
		}
	}

	private void Wake()
	{
		SkinnedMeshRenderer skin = _target.Skin;
		if (NativeObjects.Gone(skin) || NativeObjects.GoneAt(_animatorAt))
		{
			return;
		}
		bool flag = skin.isVisible || InView(skin);
		if (flag == _shown)
		{
			return;
		}
		_shown = flag;
		Animator animator = _animator;
		if (!flag)
		{
			animator.cullingMode = _culling;
			return;
		}
		animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
		if (animator.isActiveAndEnabled)
		{
			animator.Update(0f);
		}
	}

	private static bool InView(Renderer skin)
	{
		if (!Scene.HasEye)
		{
			return false;
		}
		if (!EngineCalls.Bounds(skin, out var center, out var extents))
		{
			Bounds bounds = skin.bounds;
			center = bounds.center;
			extents = bounds.extents;
		}
		UnityEngine.Vector3 eye = Scene.Eye;
		UnityEngine.Vector3 eyeForward = Scene.EyeForward;
		float radius = (float)System.Math.Sqrt(extents.x * extents.x + extents.y * extents.y + extents.z * extents.z);
		return !CullMath.Hidden(wasHidden: false, center.x - eye.x, center.y - eye.y, center.z - eye.z, radius, 0f, eyeForward.x, eyeForward.y, eyeForward.z, Scene.TanCone);
	}

	internal static void TickAll()
	{
		int count = Frame.Count;
		for (int num = Following.Count - 1; num >= 0; num--)
		{
			PoseCopy poseCopy = Following[num];
			if (poseCopy._solvers.Length != 0)
			{
				if (poseCopy._frame != count)
				{
					poseCopy.Begin(count);
				}
				if (poseCopy._expected > 0)
				{
					continue;
				}
			}
			ApplyFollowing(num);
		}
	}

	private static void ApplyFollowing(int i)
	{
		PoseCopy poseCopy = Following[i];
		try
		{
			if (poseCopy.Apply())
			{
				return;
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Logger.ErrorOnce("visual-pose-copy-failed", "ForgeVisual pose copy failed and stopped following: " + ex);
		}
		poseCopy.Unfollow();
		Following.RemoveAt(i);
	}

	internal static void StopAll()
	{
		foreach (PoseCopy item in Following)
		{
			item.Unfollow();
		}
		Following.Clear();
		RestoreHeld();
	}

	private void Unfollow()
	{
		_following = false;
		if (_solved != null)
		{
			IK[] solvers = _solvers;
			foreach (IK iK in solvers)
			{
				if (NativeObjects.Gone(iK))
				{
					continue;
				}
				IKSolver iKSolver = iK.GetIKSolver();
				if (iKSolver != null)
				{
					IKSolver.UpdateDelegate onPostUpdate = iKSolver.OnPostUpdate;
					if (onPostUpdate != null)
					{
						iKSolver.OnPostUpdate = Il2CppSystem.Delegate.Remove(onPostUpdate, _solved)?.Cast<IKSolver.UpdateDelegate>();
					}
				}
			}
		}
		_solvers = System.Array.Empty<IK>();
		_solved = null;
		if (!_shown)
		{
			_shown = true;
			if (!NativeObjects.GoneAt(_animatorAt))
			{
				_animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			}
		}
	}

	public void Release()
	{
		if (_following)
		{
			Unfollow();
			Following.Remove(this);
		}
		Unreport();
		PutBack();
		Carried.Remove(this);
		_held?.Destroy();
		_held = null;
		if (_animator != null && !_animator.WasCollected)
		{
			_animator.cullingMode = _culling;
		}
	}
}
