using System;
using System.Collections.Generic;
using System.Numerics;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public sealed class ChainBinding
{
	private readonly Transform _anchor;

	private readonly Transform? _body;

	private readonly Renderer? _seenBy;

	private readonly Transform[] _bones;

	private readonly int[] _child;

	private readonly UnityEngine.Vector3[] _tip;

	private readonly UnityEngine.Quaternion[] _rest;

	private readonly ChainCapsule[] _capsules;

	private readonly ChainState _state;

	private readonly double[] _matrix = new double[16];

	private readonly double[] _body3 = new double[3];

	private readonly IntPtr _anchorAt;

	private readonly IntPtr _bodyAt;

	private readonly IntPtr[] _boneAt;

	private readonly IntPtr[] _capsuleAt;

	private readonly float _cull;

	private readonly int _layers;

	private readonly double _scale;

	private readonly UnityEngine.Quaternion _boundTurn;

	private readonly float _boundLean;

	private byte _last;

	private double _steppedAt = double.NaN;

	internal bool Bound = true;

	internal ChainBinding(Transform anchor, IReadOnlyList<Transform[]> strands, ChainSpec spec, IReadOnlyList<ChainCapsule>? capsules, bool linkSide, bool loop, Transform? body, Renderer? seenBy, Func<int, int, ChainLimit?>? limit)
	{
		if (!EngineCalls.Prepare(out string why))
		{
			throw new InvalidOperationException("an engine call is missing (" + why + ")");
		}
		_anchor = anchor;
		_body = body;
		_seenBy = seenBy;
		_anchorAt = anchor.Pointer;
		_bodyAt = body?.Pointer ?? IntPtr.Zero;
		ChainShape chainShape = new ChainShape();
		List<Transform> list = new List<Transform>();
		List<int> list2 = new List<int>();
		List<UnityEngine.Vector3> list3 = new List<UnityEngine.Vector3>();
		List<int[]> list4 = new List<int[]>();
		UnityEngine.Quaternion quaternion = (_boundTurn = anchor.rotation);
		_scale = spec.Scale;
		UnityEngine.Quaternion quaternion2 = UnityEngine.Quaternion.Inverse(quaternion);
		UnityEngine.Vector3 position = anchor.position;
		UnityEngine.Vector3 vector = ((seenBy != null) ? seenBy.transform.up : ((body != null) ? body.up : UnityEngine.Vector3.up));
		_boundLean = UnityEngine.Vector3.Angle(vector, UnityEngine.Vector3.up);
		UnityEngine.Quaternion quaternion3 = UnityEngine.Quaternion.FromToRotation(vector, UnityEngine.Vector3.up) * quaternion;
		chainShape.Bound(quaternion3.x, quaternion3.y, quaternion3.z, quaternion3.w);
		for (int i = 0; i < strands.Count; i++)
		{
			Transform[] array = strands[i];
			if (array == null || array.Length < 2)
			{
				throw new ArgumentException("a strand needs at least two bones");
			}
			int[] array2 = new int[array.Length + 1];
			UnityEngine.Vector3 vector2 = quaternion2 * (array[0].position - position);
			array2[0] = chainShape.AddRoot(vector2.x, vector2.y, vector2.z);
			for (int j = 1; j <= array.Length; j++)
			{
				UnityEngine.Vector3 position2 = array[j - 1].position;
				UnityEngine.Vector3 vector3 = ((j < array.Length) ? array[j].position : (position2 + (position2 - array[j - 2].position)));
				UnityEngine.Vector3 vector4 = quaternion2 * (vector3 - position2);
				ChainLimit? chainLimit = limit?.Invoke(i, j - 1);
				UnityEngine.Quaternion quaternion4 = quaternion2 * array[j - 1].rotation;
				array2[j] = chainShape.Add(array2[j - 1], Math.Max(vector4.magnitude, 0.0001), vector4.x, vector4.y, vector4.z, 1.0, 1.0, -1.0, rigid: false, chainLimit?.Turned(quaternion4.x, quaternion4.y, quaternion4.z, quaternion4.w));
			}
			for (int k = 0; k < array.Length; k++)
			{
				list.Add(array[k]);
				list2.Add(array2[k + 1]);
				UnityEngine.Vector3 position3 = array[k].position;
				list3.Add(array[k].InverseTransformPoint((k + 1 < array.Length) ? array[k + 1].position : (position3 + (position3 - array[k - 1].position))));
			}
			list4.Add(array2);
		}
		if (linkSide)
		{
			chainShape.LinkSide(list4, loop);
		}
		_bones = list.ToArray();
		_child = list2.ToArray();
		_tip = list3.ToArray();
		_rest = new UnityEngine.Quaternion[_bones.Length];
		for (int l = 0; l < _bones.Length; l++)
		{
			_rest[l] = _bones[l].localRotation;
		}
		_capsules = ((capsules == null) ? Array.Empty<ChainCapsule>() : new List<ChainCapsule>(capsules).ToArray());
		_boneAt = new IntPtr[_bones.Length];
		for (int m = 0; m < _bones.Length; m++)
		{
			_boneAt[m] = _bones[m].Pointer;
		}
		_capsuleAt = new IntPtr[_capsules.Length];
		for (int n = 0; n < _capsules.Length; n++)
		{
			_capsuleAt[n] = _capsules[n].Bone?.Pointer ?? IntPtr.Zero;
		}
		_state = new ChainState(chainShape, spec)
		{
			Capsules = _capsules.Length
		};
		if (_capsules.Length != 0)
		{
			SetCapsules();
			ReadAnchor();
			_state.Rest(_matrix);
		}
		_cull = (float)(25.0 * spec.Scale);
		_layers = (((object)seenBy == null) ? (-1) : (1 << seenBy.gameObject.layer));
	}

	internal bool Step(double time, UnityEngine.Vector3 eye, int eyeLayers)
	{
		if (NativeObjects.GoneAt(_anchorAt))
		{
			return false;
		}
		UnityEngine.Matrix4x4 m = EngineCalls.LocalToWorld(_anchorAt);
		float num = m.m03 - eye.x;
		float num2 = m.m13 - eye.y;
		float num3 = m.m23 - eye.z;
		if ((eyeLayers & _layers) != 0 && num * num + num2 * num2 + num3 * num3 > _cull * _cull)
		{
			_last = 2;
			return true;
		}
		if ((object)_seenBy != null && !NativeObjects.Gone(_seenBy) && !_seenBy.isVisible)
		{
			_last = 3;
			return true;
		}
		_last = 1;
		_steppedAt = time;
		ReadAnchor(m);
		if (!NativeObjects.GoneAt(_bodyAt))
		{
			UnityEngine.Vector3 vector = EngineCalls.Position(_bodyAt);
			_body3[0] = vector.x;
			_body3[1] = vector.y;
			_body3[2] = vector.z;
		}
		else
		{
			_body3[0] = m.m03;
			_body3[1] = m.m13;
			_body3[2] = m.m23;
		}
		SetCapsules();
		_state.Update(time, _matrix, _body3);
		double[] nodes = _state.Nodes;
		for (int i = 0; i < _bones.Length; i++)
		{
			IntPtr intPtr = _boneAt[i];
			if (NativeObjects.GoneAt(intPtr))
			{
				return false;
			}
			int num4 = _child[i] * 3;
			UnityEngine.Matrix4x4 m2 = EngineCalls.LocalToWorld(intPtr);
			System.Numerics.Vector3 vector2 = new System.Numerics.Vector3(m2.m03, m2.m13, m2.m23);
			System.Numerics.Vector3 vector3 = BodyConvert.N(EngineCalls.Point(in m2, _tip[i]));
			System.Numerics.Quaternion q = BodyMath.FromTo(to: new System.Numerics.Vector3((float)nodes[num4], (float)nodes[num4 + 1], (float)nodes[num4 + 2]) - vector2, from: vector3 - vector2) * BodyConvert.N(EngineCalls.Rotation(intPtr));
			EngineCalls.SetRotation(intPtr, BodyConvert.U(q));
		}
		return true;
	}

	private void ReadAnchor()
	{
		ReadAnchor(EngineCalls.LocalToWorld(_anchorAt));
	}

	private void ReadAnchor(UnityEngine.Matrix4x4 m)
	{
		_matrix[0] = m.m00;
		_matrix[1] = m.m10;
		_matrix[2] = m.m20;
		_matrix[3] = m.m30;
		_matrix[4] = m.m01;
		_matrix[5] = m.m11;
		_matrix[6] = m.m21;
		_matrix[7] = m.m31;
		_matrix[8] = m.m02;
		_matrix[9] = m.m12;
		_matrix[10] = m.m22;
		_matrix[11] = m.m32;
		_matrix[12] = m.m03;
		_matrix[13] = m.m13;
		_matrix[14] = m.m23;
		_matrix[15] = m.m33;
	}

	private void SetCapsules()
	{
		for (int i = 0; i < _capsules.Length; i++)
		{
			ChainCapsule chainCapsule = _capsules[i];
			if (NativeObjects.GoneAt(_capsuleAt[i]))
			{
				_state.SetCapsule(i, 0.0, -1000000.0, 0.0, 0.0, -1000000.0, 0.0, 0.0);
				continue;
			}
			UnityEngine.Matrix4x4 m = EngineCalls.LocalToWorld(_capsuleAt[i]);
			UnityEngine.Vector3 vector = EngineCalls.Point(in m, chainCapsule.A);
			UnityEngine.Vector3 vector2 = EngineCalls.Point(in m, chainCapsule.B);
			_state.SetCapsule(i, vector.x, vector.y, vector.z, vector2.x, vector2.y, vector2.z, chainCapsule.Radius);
		}
	}

	public string Describe()
	{
		if (!Bound)
		{
			return "released";
		}
		UnityEngine.Vector3 eulerAngles = _boundTurn.eulerAngles;
		UnityEngine.Quaternion b = (NativeObjects.GoneAt(_anchorAt) ? _boundTurn : _anchor.rotation) * UnityEngine.Quaternion.Inverse(_boundTurn);
		UnityEngine.Quaternion quaternion = new UnityEngine.Quaternion(0f, b.y, 0f, b.w);
		float num = Mathf.Sqrt(quaternion.y * quaternion.y + quaternion.w * quaternion.w);
		quaternion = ((num < 1E-06f) ? UnityEngine.Quaternion.identity : new UnityEngine.Quaternion(0f, quaternion.y / num, 0f, quaternion.w / num));
		float value = UnityEngine.Quaternion.Angle(quaternion, b);
		float value2 = UnityEngine.Quaternion.Angle(UnityEngine.Quaternion.identity, quaternion);
		string text = (Chains.Enabled ? (_last switch
		{
			1 => $"stepped {(double)Scene.Now - _steppedAt:0.00} s ago",
			2 => "not stepped: too far from the eye",
			3 => "not stepped: not seen",
			_ => "not stepped yet",
		}) : "not stepped: chain physics switched off (held in the bound shape)");
		string value3 = text;
		int num2 = 0;
		double num3 = double.MaxValue;
		double num4 = 0.0;
		for (int i = 0; i < _capsules.Length; i++)
		{
			double item = _state.CapsuleState(i).Radius;
			if (item <= 0.0)
			{
				num2++;
			}
			num3 = Math.Min(num3, item);
			num4 = Math.Max(num4, item);
		}
		string value4 = ((_capsules.Length == 0) ? "no capsules" : $"{_capsules.Length} capsules, {num2} cut to nothing, radii {num3:0.000}..{num4:0.000} m");
		return $"scale {_scale:0.###}; anchor bound at ({eulerAngles.x:0},{eulerAngles.y:0},{eulerAngles.z:0}) deg with the model {_boundLean:0} deg off upright (taken out), turned since by {value2:0} deg about the vertical and {value:0} deg otherwise; {value3}; {(_state.Asleep ? "asleep" : "awake")}; farthest node {_state.Strayed() * 100.0:0.0} cm from its bound shape; {value4}";
	}

	public void Release()
	{
		if (Bound)
		{
			Bound = false;
			Chains.Forget(this);
			Hold();
		}
	}

	internal void Hold()
	{
		for (int i = 0; i < _bones.Length; i++)
		{
			if (!NativeObjects.Gone(_bones[i]))
			{
				_bones[i].localRotation = _rest[i];
			}
		}
	}

	internal void Restart()
	{
		_state.Restart();
	}
}
