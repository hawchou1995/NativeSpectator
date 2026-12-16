using System;
using System.Collections.Generic;
using System.Numerics;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeVisual;

public sealed class PoseTarget
{
	private readonly Transform[] _bones;

	private readonly UnityEngine.Vector3[] _restPosition;

	private readonly UnityEngine.Quaternion[] _restRotation;

	internal bool[] Skipped { get; }

	public Transform Root { get; }

	internal SkinnedMeshRenderer Skin { get; }

	public float HeadHeight { get; }

	public IReadOnlyList<PoseLink> Links { get; }

	public IReadOnlyList<PoseReach> Reach { get; }

	public int HoldsIn { get; internal set; } = -1;

	internal PoseCopy? Reported { get; set; }

	internal System.Numerics.Quaternion[] Unframe { get; }

	internal System.Numerics.Vector3 RootRest { get; }

	internal System.Numerics.Vector3[] RestAt { get; }

	internal Transform[] Bones => _bones;

	internal (float[] Gap, float[] Tip, int[] Link)? Fingers { get; private init; }

	private PoseTarget(Transform root, SkinnedMeshRenderer skin, IReadOnlyList<PoseLink> links, IReadOnlyList<PoseReach> reach, Transform[] bones, bool[] skipped, System.Numerics.Quaternion[] unframe, System.Numerics.Vector3[] restAt, float headHeight)
	{
		Root = root;
		Skin = skin;
		Reach = reach;
		RestAt = restAt;
		RootRest = restAt[0];
		Skipped = skipped;
		HeadHeight = headHeight;
		Links = links;
		_bones = bones;
		Unframe = unframe;
		_restPosition = new UnityEngine.Vector3[bones.Length];
		_restRotation = new UnityEngine.Quaternion[bones.Length];
		for (int i = 0; i < bones.Length; i++)
		{
			if (bones[i] != null)
			{
				_restPosition[i] = bones[i].localPosition;
				_restRotation[i] = bones[i].localRotation;
			}
		}
	}

	public Transform Bone(int link)
	{
		return _bones[link];
	}

	public void Rest()
	{
		Reported?.Unreport();
		for (int i = 0; i < _bones.Length; i++)
		{
			if (_bones[i] != null && !_bones[i].WasCollected)
			{
				_bones[i].localPosition = _restPosition[i];
				_bones[i].localRotation = _restRotation[i];
			}
		}
	}

	internal static PoseTarget? Read(Transform root, SkinnedMeshRenderer skin, IReadOnlyList<PoseLink> links, string label, IReadOnlyList<PoseReach>? reach = null)
	{
		string text = PoseSolver.Validate(links);
		if (text != null)
		{
			Error(label, "the links are wrong: " + text);
			return null;
		}
		Il2CppReferenceArray<Transform> bones = skin.bones;
		Mesh sharedMesh = skin.sharedMesh;
		Il2CppStructArray<UnityEngine.Matrix4x4> il2CppStructArray = ((sharedMesh != null) ? sharedMesh.bindposes : null);
		if (bones == null || il2CppStructArray == null || il2CppStructArray.Length != bones.Length)
		{
			Error(label, "the model has no bind poses");
			return null;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
		for (int i = 0; i < bones.Length; i++)
		{
			if (bones[i] != null)
			{
				dictionary.TryAdd(bones[i].name, i);
			}
		}
		UnityEngine.Matrix4x4 matrix4x = root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
		Transform[] array = new Transform[links.Count];
		System.Numerics.Vector3[] array2 = new System.Numerics.Vector3[links.Count];
		System.Numerics.Quaternion[] array3 = new System.Numerics.Quaternion[links.Count];
		int[] array4 = new int[links.Count];
		string text2 = "";
		bool[] array5 = new bool[links.Count];
		for (int j = 0; j < links.Count; j++)
		{
			array4[j] = -1;
			if (!dictionary.TryGetValue(links[j].Model, out var value))
			{
				if (links[j].Optional)
				{
					array5[j] = true;
				}
				else
				{
					text2 = text2 + ((text2.Length > 0) ? ", " : "") + links[j].Model;
				}
			}
			else
			{
				UnityEngine.Matrix4x4 matrix4x2 = matrix4x * il2CppStructArray[value].inverse;
				array4[j] = value;
				array[j] = bones[value];
				array2[j] = BodyConvert.N(matrix4x2.GetColumn(3));
				array3[j] = BodyConvert.N(matrix4x2.rotation);
			}
		}
		if (text2.Length > 0)
		{
			Error(label, "the model lacks the bones " + text2);
			return null;
		}
		float headHeight = 0f;
		for (int k = 0; k < links.Count; k++)
		{
			if (links[k].Body == BodyBone.Head)
			{
				headHeight = array2[k].Y;
			}
		}
		return new PoseTarget(root, skin, links, reach ?? Array.Empty<PoseReach>(), array, PoseSolver.Skipped(links, array5), PoseSolver.Unframe(links, array2, array3), array2, headHeight)
		{
			Fingers = FingerSkins(links, array4, array2, sharedMesh, matrix4x, label)
		};
	}

	private static (float[] Gap, float[] Tip, int[] Link)? FingerSkins(IReadOnlyList<PoseLink> links, int[] skinOf, System.Numerics.Vector3[] position, Mesh mesh, UnityEngine.Matrix4x4 toRoot, string label)
	{
		IReadOnlyList<PoseLink> links2 = links;
		List<int> joints = new List<int>();
		for (int i = 0; i < links2.Count; i++)
		{
			if (skinOf[i] >= 0 && FingerSkin.Joint(links2[i].Body) >= 0)
			{
				joints.Add(i);
			}
		}
		if (joints.Count == 0)
		{
			return null;
		}
		(System.Numerics.Vector3[], int[])? tuple = FingerSkin.Read(mesh, toRoot, label);
		if (tuple.HasValue)
		{
			(System.Numerics.Vector3[], int[]) valueOrDefault = tuple.GetValueOrDefault();
			int count = joints.Count;
			int[] array = new int[count];
			System.Numerics.Vector3[] array2 = new System.Numerics.Vector3[count];
			System.Numerics.Vector3[] array3 = new System.Numerics.Vector3[count];
			System.Numerics.Vector3[] array4 = new System.Numerics.Vector3[count];
			System.Numerics.Vector3[] array5 = array3;
			System.Numerics.Vector3[] array6 = array2;
			int[] array7 = array;
			for (int j = 0; j < count; j++)
			{
				int num = joints[j];
				int num2 = FingerSkin.Joint(links2[num].Body);
				array7[j] = skinOf[num];
				array6[j] = position[num];
				int num3 = ((num2 % 3 < 2) ? LinkOf(num2 + 1) : (-1));
				int num4 = ((num2 % 3 > 0) ? LinkOf(num2 - 1) : (-1));
				array5[j] = ((num3 >= 0) ? position[num3] : FingerSkin.None);
				array4[j] = ((num4 >= 0) ? (position[num] - position[num4]) : System.Numerics.Vector3.Zero);
			}
			float[] array8 = new float[count];
			float[] array9 = new float[count];
			float[] array10 = array8;
			FingerFit.Measure(valueOrDefault.Item1, valueOrDefault.Item2, array7, array6, array5, array4, array10, array9);
			float[] array11 = new float[30];
			bool[] array12 = new bool[30];
			float[] array13 = array11;
			float[] array14 = new float[30];
			float[] array15 = new float[30];
			float[] array16 = new float[30];
			int[] array17 = new int[30];
			float[] array18 = array16;
			float[] array19 = array15;
			float[] array20 = array14;
			Array.Fill(array17, -1);
			for (int k = 0; k < count; k++)
			{
				int num5 = FingerSkin.Joint(links2[joints[k]].Body);
				array12[num5] = true;
				ref float reference = ref array20[num5];
				ref float reference2 = ref array18[num5];
				ref int reference3 = ref array17[num5];
				float num6 = array10[k];
				float num7 = array9[k];
				int num8 = joints[k];
				reference = num6;
				reference2 = num7;
				reference3 = num8;
				array13[num5] = FingerFit.OwnRatio(num5 % 15, array10[k], array9[k]);
			}
			if (!FingerSkin.Say(array13, array12, label))
			{
				return null;
			}
			for (int l = 0; l < 30; l++)
			{
				array19[l] = FingerFit.Gap(l % 15, array20[l], array13[l]);
			}
			return (array19, array18, array17);
		}
		return null;
		int LinkOf(int joint)
		{
			foreach (int item in joints)
			{
				if (FingerSkin.Joint(links2[item].Body) == joint)
				{
					return item;
				}
			}
			return -1;
		}
	}

	internal static void Error(string label, string why)
	{
		Plugin.Logger.ErrorOnce("visual-pose-copy-model-does-not-follow", "ForgeVisual pose copy " + label + ": " + why + "; the model does not follow the body.");
	}
}
