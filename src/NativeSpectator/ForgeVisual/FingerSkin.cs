using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

internal static class FingerSkin
{
	internal sealed class Hand
	{
		private readonly Transform?[] _bones;

		private readonly float[] _gap;

		private readonly float[] _tip;

		private readonly IntPtr[] _up = new IntPtr[5];

		private readonly System.Numerics.Vector3[] _at = new System.Numerics.Vector3[15];

		private readonly System.Numerics.Vector3[] _lever = new System.Numerics.Vector3[15];

		private readonly System.Numerics.Vector3[] _normal = new System.Numerics.Vector3[15];

		private readonly System.Numerics.Quaternion[] _turn = new System.Numerics.Quaternion[15];

		private readonly System.Numerics.Quaternion[] _local = new System.Numerics.Quaternion[3];

		private readonly float[] _worldGap = new float[15];

		private readonly float[] _worldTip = new float[15];

		private bool _padded;

		internal Hand(Transform?[] bones, float[] gap, float[] tip)
		{
			_bones = bones;
			_gap = gap;
			_tip = tip;
			for (int i = 0; i < 5; i++)
			{
				IntPtr[] up = _up;
				int num = i;
				Transform transform = bones[3 * i];
				up[num] = (((object)transform != null && transform.parent != null) ? transform.parent.Pointer : IntPtr.Zero);
			}
		}

		internal void Fit(float scale = 1f)
		{
			for (int i = 0; i < 15; i++)
			{
				ref float reference = ref _worldGap[i];
				ref float reference2 = ref _worldTip[i];
				float num = _gap[i] * scale;
				float num2 = _tip[i] * scale;
				reference = num;
				reference2 = num2;
			}
			for (int j = 0; j < 15; j++)
			{
				Transform transform = _bones[j];
				if (transform == null || transform.WasCollected)
				{
					ref System.Numerics.Vector3 reference3 = ref _at[j];
					ref System.Numerics.Quaternion reference4 = ref _turn[j];
					System.Numerics.Vector3 none = None;
					System.Numerics.Quaternion identity = System.Numerics.Quaternion.Identity;
					reference3 = none;
					reference4 = identity;
				}
				else
				{
					_at[j] = BodyConvert.N(EngineCalls.Position(transform.Pointer));
					_turn[j] = BodyConvert.N(EngineCalls.Rotation(transform.Pointer));
				}
			}
			if (!_padded && !(_padded = FingerFit.Pads(_at, _turn, _worldTip, _lever, _normal)))
			{
				return;
			}
			for (int k = 0; k < 5; k++)
			{
				int num3 = 3 * k;
				if (!(_up[k] == IntPtr.Zero) && !float.IsNaN(_at[num3].X) && !float.IsNaN(_at[num3 + 1].X) && !float.IsNaN(_at[num3 + 2].X))
				{
					FingerFit.Reach(_at.AsSpan(num3, 3), _turn.AsSpan(num3, 3), BodyConvert.N(EngineCalls.Rotation(_up[k])), _lever.AsSpan(num3, 3), _normal.AsSpan(num3, 3), _worldGap.AsSpan(num3, 3), (k == 0) ? 1 : 0, _local);
					for (int l = ((k == 0) ? 1 : 0); l < 3; l++)
					{
						IntPtr pointer = _bones[num3 + l].Pointer;
						EngineCalls.Local(pointer, out var position, out var _);
						EngineCalls.SetLocal(pointer, position, BodyConvert.U(_local[l]));
					}
				}
			}
		}
	}

	internal const int Joints = 30;

	private static readonly string[] Fingers = new string[5] { "thumb", "index", "middle", "ring", "little" };

	internal static readonly System.Numerics.Vector3 None = new System.Numerics.Vector3(float.NaN, float.NaN, float.NaN);

	internal static bool Off { get; private set; }

	internal static string Unfit(bool off)
	{
		Off = off;
		if (!off)
		{
			return "finger fit on";
		}
		return "finger fit off (this session)";
	}

	internal static int Joint(BodyBone bone)
	{
		int num = (int)(bone - 24);
		if (num < 0 || num >= 30)
		{
			return -1;
		}
		return num;
	}

	internal static (System.Numerics.Vector3[] Vertices, int[] Bones)? Read(Mesh mesh, UnityEngine.Matrix4x4 toRoot, string label)
	{
		if (!mesh.isReadable)
		{
			Plugin.Notice("visual-finger-fit-skipped " + label + ": the model's mesh is not readable, so its fingers are not fitted to the game glove's grip");
			return null;
		}
		UnityEngine.Vector3[] array = Il2CppArrays.ToManaged(mesh.vertices);
		BoneWeight[] array2 = Il2CppArrays.ToManaged(mesh.boneWeights);
		if (array2.Length != array.Length)
		{
			Plugin.Notice("visual-finger-fit-skipped " + label + ": the model's mesh has no bone weights, so its fingers are not fitted to the game glove's grip");
			return null;
		}
		System.Numerics.Vector3[] array3 = new System.Numerics.Vector3[array.Length];
		int[] array4 = new int[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array3[i] = BodyConvert.N(toRoot.MultiplyPoint3x4(array[i]));
			BoneWeight boneWeight = array2[i];
			array4[i] = ((boneWeight.weight0 >= 0.5f) ? boneWeight.boneIndex0 : ((boneWeight.weight1 >= 0.5f) ? boneWeight.boneIndex1 : ((boneWeight.weight2 >= 0.5f) ? boneWeight.boneIndex2 : ((boneWeight.weight3 >= 0.5f) ? boneWeight.boneIndex3 : (-1)))));
		}
		return (array3, array4);
	}

	internal static bool Say(float[] ratio, bool[] present, string label)
	{
		bool flag = false;
		string text = null;
		string text2 = null;
		string text3 = null;
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < 30; i++)
		{
			int joint = i % 15;
			if (i == 0 || i == 15)
			{
				stringBuilder.Append((i == 0) ? " left" : "; right");
			}
			if (!present[i] || !FingerFit.Fits(joint))
			{
				ratio[i] = 0f;
				continue;
			}
			stringBuilder.Append(' ').Append(Name(i)).Append(' ')
				.Append((ratio[i] > 0f) ? ratio[i].ToString("0.00", CultureInfo.InvariantCulture) : "-");
			if (ratio[i] <= 0f)
			{
				text3 = ((text3 != null) ? (text3 + ", ") : "") + Name(i);
				continue;
			}
			if (ratio[i] < 0.4f)
			{
				text = ((text != null) ? (text + ", ") : "") + Name(i);
			}
			if (ratio[i] > 1.25f)
			{
				text2 = ((text2 != null) ? (text2 + ", ") : "") + Name(i);
			}
			flag |= FingerFit.Bounded(ratio[i]) != 1f;
		}
		Plugin.Notice("visual-finger-fit " + label + ": finger skin over the game glove's at each joint," + stringBuilder?.ToString() + "; fitted between " + 0.4f.ToString("0.##", CultureInfo.InvariantCulture) + " and " + 1.25f.ToString("0.##", CultureInfo.InvariantCulture));
		if (text != null || text2 != null)
		{
			Plugin.Notice("visual-finger-fit-bounded " + label + ":" + ((text != null) ? (" thinner than " + 0.4f.ToString("0.##", CultureInfo.InvariantCulture) + " of the glove at " + text + ", closed only as far as that and the rest of the gap stays;") : "") + ((text2 != null) ? (" thicker than " + 1.25f.ToString("0.##", CultureInfo.InvariantCulture) + " of the glove at " + text2 + ", opened only as far as that and the rest sinks into what is held;") : ""));
		}
		if (text3 != null)
		{
			Plugin.Notice("visual-finger-fit-skipped " + label + ": fewer than five vertices are skinned mostly to " + text3 + ", so those joints keep the game's bend");
		}
		return flag;
	}

	private static string Name(int k)
	{
		return Fingers[k % 15 / 3] + (k % 3 + 1);
	}
}
