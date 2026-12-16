using System;
using UnityEngine;

namespace ForgeVisual;

public sealed class ArmDrive
{
	private static readonly Quaternion Unturned = new Quaternion(0f, 0f, 0f, 1f);

	private readonly Transform?[] _bones = new Transform[26];

	private readonly Quaternion[] _turn = new Quaternion[26];

	private readonly Quaternion[] _from = new Quaternion[26];

	private readonly Quaternion[] _written = new Quaternion[26];

	private readonly Vector3[] _move = new Vector3[26];

	private readonly Vector3[] _fromAt = new Vector3[26];

	private readonly Vector3[] _writtenAt = new Vector3[26];

	private readonly float[] _weight = new float[26];

	private readonly bool[] _driven = new bool[26];

	private readonly bool[] _moved = new bool[26];

	private int _drivenCount;

	private int _setCount;

	private readonly float[] _size = new float[26];

	private readonly Vector3[] _fromSize = new Vector3[26];

	private readonly Vector3[] _writtenSize = new Vector3[26];

	private readonly bool[] _sized = new bool[26];

	private int _sizedCount;

	private int _sizeCount;

	public int ForearmTwists { get; private set; }

	public int UpperArmTwists { get; private set; }

	public bool Driven
	{
		get
		{
			if (_drivenCount <= 0)
			{
				return _sizedCount > 0;
			}
			return true;
		}
	}

	private ArmDrive()
	{
	}

	public static ArmDrive? Bind(Animator body, bool right, out string? refusal)
	{
		if (body == null || body.WasCollected)
		{
			throw new ArgumentNullException("body");
		}
		refusal = null;
		if (!body.isHuman)
		{
			refusal = "the body is not humanoid";
			return null;
		}
		ArmDrive armDrive = new ArmDrive();
		Transform boneTransform = body.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
		Transform boneTransform2 = body.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
		Transform boneTransform3 = body.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
		if (boneTransform == null || boneTransform2 == null || boneTransform3 == null)
		{
			refusal = "the body has no " + (right ? "right" : "left") + " upper arm, forearm or hand bone";
			return null;
		}
		Transform[] bones = armDrive._bones;
		int index = ArmJoint.UpperArm.Index;
		Transform[] bones2 = armDrive._bones;
		int index2 = ArmJoint.Forearm.Index;
		Transform?[] bones3 = armDrive._bones;
		int index3 = ArmJoint.Hand.Index;
		Transform transform = boneTransform;
		Transform transform2 = boneTransform2;
		Transform transform3 = boneTransform3;
		bones[index] = transform;
		bones2[index2] = transform2;
		bones3[index3] = transform3;
		int num = (right ? 39 : 24);
		for (int i = 0; i < 15; i++)
		{
			armDrive._bones[3 + i] = body.GetBoneTransform((HumanBodyBones)(num + i));
		}
		armDrive.UpperArmTwists = Twists(boneTransform, boneTransform2, armDrive._bones, 22);
		armDrive.ForearmTwists = Twists(boneTransform2, boneTransform3, armDrive._bones, 18);
		return armDrive;
	}

	private static int Twists(Transform bone, Transform next, Transform?[] bones, int first)
	{
		Vector3 localPosition = next.localPosition;
		float magnitude = localPosition.magnitude;
		if (magnitude < 1E-05f)
		{
			return 0;
		}
		int num = 0;
		Span<float> span = stackalloc float[4];
		for (int i = 0; i < bone.childCount; i++)
		{
			Transform child = bone.GetChild(i);
			if (child.Pointer == next.Pointer)
			{
				continue;
			}
			Vector3 localPosition2 = child.localPosition;
			float num2 = Vector3.Dot(localPosition2, localPosition) / magnitude;
			if (num2 < 0.02f * magnitude || num2 > 0.98f * magnitude || (localPosition2 - localPosition * (num2 / magnitude)).magnitude > 0.02f * magnitude)
			{
				continue;
			}
			int num3 = num;
			while (num3 > 0 && span[num3 - 1] > num2)
			{
				num3--;
			}
			if (num3 < 4)
			{
				Transform[] array;
				int num5;
				float num6;
				Transform transform;
				for (int num4 = Math.Min(num, 3); num4 > num3; num4--)
				{
					ref float reference = ref span[num4];
					array = bones;
					num5 = first + num4;
					num6 = span[num4 - 1];
					transform = bones[first + num4 - 1];
					reference = num6;
					array[num5] = transform;
				}
				ref float reference2 = ref span[num3];
				array = bones;
				num5 = first + num3;
				num6 = num2;
				transform = child;
				reference2 = num6;
				array[num5] = transform;
				if (num < 4)
				{
					num++;
				}
			}
		}
		return num;
	}

	public Transform? Bone(ArmJoint joint)
	{
		return _bones[joint.Index];
	}

	public void Set(ArmJoint joint, Quaternion turn, Vector3 move = default(Vector3), float weight = 1f)
	{
		int index = joint.Index;
		bool num = _weight[index] > 0f;
		bool flag = weight <= 0f || (turn.x == 0f && turn.y == 0f && turn.z == 0f && move.x == 0f && move.y == 0f && move.z == 0f);
		ref Quaternion reference = ref _turn[index];
		ref Vector3 reference2 = ref _move[index];
		ref float reference3 = ref _weight[index];
		Quaternion quaternion = turn;
		Vector3 vector = move;
		float num2 = (flag ? 0f : Math.Min(weight, 1f));
		reference = quaternion;
		reference2 = vector;
		reference3 = num2;
		if (num != !flag)
		{
			_setCount += ((!flag) ? 1 : (-1));
		}
	}

	public void Size(ArmJoint joint, float size)
	{
		if (!(size > 0f))
		{
			throw new ArgumentOutOfRangeException("size", "a joint's size is above 0");
		}
		int index = joint.Index;
		bool flag = _size[index] != 0f;
		_size[index] = ((size == 1f) ? 0f : size);
		if (flag != (_size[index] != 0f))
		{
			_sizeCount += ((!flag) ? 1 : (-1));
		}
	}

	public void Clear(ArmJoint joint)
	{
		Set(joint, Unturned, default(Vector3), 0f);
		Size(joint, 1f);
	}

	public void Clear()
	{
		Array.Clear(_weight);
		Array.Clear(_size);
		_setCount = 0;
		_sizeCount = 0;
	}

	public void Apply()
	{
		if (_setCount != 0 || _drivenCount != 0)
		{
			for (int i = 0; i < 26; i++)
			{
				One(i);
			}
		}
		if (_sizeCount != 0 || _sizedCount != 0)
		{
			for (int j = 0; j < 26; j++)
			{
				Sized(j);
			}
		}
	}

	private void Sized(int i)
	{
		bool flag = _size[i] == 0f;
		if (!_sized[i] && flag)
		{
			return;
		}
		Transform transform = _bones[i];
		if (transform == null || transform.WasCollected)
		{
			return;
		}
		Vector3 localScale = transform.localScale;
		bool flag2 = _sized[i] && localScale == _writtenSize[i];
		if (flag)
		{
			if (flag2)
			{
				transform.localScale = _fromSize[i];
			}
			_sized[i] = false;
			_sizedCount--;
			return;
		}
		if (!flag2)
		{
			_fromSize[i] = localScale;
		}
		_writtenSize[i] = _fromSize[i] * _size[i];
		transform.localScale = _writtenSize[i];
		if (!_sized[i])
		{
			_sized[i] = true;
			_sizedCount++;
		}
	}

	private void One(int i)
	{
		bool flag = _weight[i] <= 0f;
		if (!_driven[i] && flag)
		{
			return;
		}
		Transform transform = _bones[i];
		if (transform == null || transform.WasCollected)
		{
			return;
		}
		bool flag2 = _weight[i] > 0f && (_move[i].x != 0f || _move[i].y != 0f || _move[i].z != 0f);
		Quaternion localRotation = transform.localRotation;
		Vector3 vector = ((flag2 || _moved[i]) ? transform.localPosition : default(Vector3));
		bool flag3 = _driven[i] && localRotation == _written[i] && (!_moved[i] || vector == _writtenAt[i]);
		if (flag)
		{
			if (flag3)
			{
				transform.localRotation = _from[i];
				if (_moved[i])
				{
					transform.localPosition = _fromAt[i];
				}
			}
			ref bool reference = ref _driven[i];
			ref bool reference2 = ref _moved[i];
			reference = false;
			reference2 = false;
			_drivenCount--;
			return;
		}
		if (!flag3)
		{
			_from[i] = localRotation;
			if (!_moved[i])
			{
				_fromAt[i] = vector;
			}
		}
		float num = _weight[i];
		_written[i] = _from[i] * ((num >= 1f) ? _turn[i] : Quaternion.Slerp(Unturned, _turn[i], num));
		transform.localRotation = _written[i];
		if (flag2)
		{
			if (!_moved[i])
			{
				_fromAt[i] = vector;
				_moved[i] = true;
			}
			_writtenAt[i] = _fromAt[i] + _move[i] * num;
			transform.localPosition = _writtenAt[i];
		}
		else if (_moved[i])
		{
			transform.localPosition = _fromAt[i];
			_moved[i] = false;
		}
		if (!_driven[i])
		{
			_driven[i] = true;
			_drivenCount++;
		}
	}
}
