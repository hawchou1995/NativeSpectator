using System;
using System.Collections.Generic;

namespace ForgeVisual;

public sealed class JointMask
{
	private readonly List<(int[]? Joints, string? Path, bool Subtree, float Weight)> _entries = new List<(int[], string, bool, float)>();

	public static JointMask FullBody => new JointMask().Add(BodyPart.Pelvis).Add(BodyPart.Torso).Add(BodyPart.HeadNeck)
		.Add(BodyPart.LeftArm)
		.Add(BodyPart.RightArm)
		.Add(BodyPart.LeftLeg)
		.Add(BodyPart.RightLeg);

	public static JointMask UpperBody => new JointMask().AddJoints(new int[1] { 7 }, 0.5f).AddJoints(new int[1] { 8 }, 0.8f).AddJoints(new int[1] { 9 }, 1f)
		.Add(BodyPart.HeadNeck)
		.Add(BodyPart.LeftArm)
		.Add(BodyPart.RightArm);

	public static JointMask LowerBody => new JointMask().Add(BodyPart.Pelvis).Add(BodyPart.LeftLeg).Add(BodyPart.RightLeg);

	private static int[] Fingers(int first)
	{
		int[] array = new int[15];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = first + i;
		}
		return array;
	}

	private static int[] Arm(int first, int fingers)
	{
		int[] array = new int[19];
		for (int i = 0; i < 4; i++)
		{
			array[i] = first + i;
		}
		Array.Copy(Fingers(fingers), 0, array, 4, 15);
		return array;
	}

	public static int[] Joints(BodyPart part)
	{
		return part switch
		{
			BodyPart.LeftHand => new int[1] { 13 },
			BodyPart.RightHand => new int[1] { 17 },
			BodyPart.LeftFingers => Fingers(20),
			BodyPart.RightFingers => Fingers(35),
			BodyPart.LeftForearm => new int[1] { 12 },
			BodyPart.RightForearm => new int[1] { 16 },
			BodyPart.LeftArm => Arm(10, 20),
			BodyPart.RightArm => Arm(14, 35),
			BodyPart.HeadNeck => new int[2] { 18, 19 },
			BodyPart.Torso => new int[3] { 7, 8, 9 },
			BodyPart.Pelvis => new int[1],
			BodyPart.LeftLeg => new int[3] { 1, 2, 3 },
			BodyPart.RightLeg => new int[3] { 4, 5, 6 },
			_ => throw new ArgumentOutOfRangeException("part"),
		};
	}

	public JointMask Add(BodyPart part, float weight = 1f)
	{
		return AddJoints(Joints(part), weight);
	}

	public JointMask AddPath(string path, bool subtree = true, float weight = 1f)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			throw new ArgumentException("A mask path names a bone.", "path");
		}
		_entries.Add((null, path, subtree, Check(weight)));
		return this;
	}

	public JointMask AddJoints(int[] joints, float weight)
	{
		_entries.Add((joints, null, false, Check(weight)));
		return this;
	}

	private static float Check(float weight)
	{
		if (!(weight >= 0f) || !(weight <= 1f))
		{
			throw new ArgumentOutOfRangeException("weight", "A mask weight is from 0 to 1.");
		}
		return weight;
	}

	public void Resolve(float[] into, Func<int, string, bool, bool> underPath)
	{
		if (into.Length != 50)
		{
			throw new ArgumentException("One weight per clip joint.", "into");
		}
		Array.Clear(into);
		foreach (var (array, arg, arg2, val) in _entries)
		{
			if (array != null)
			{
				int[] array2 = array;
				foreach (int num in array2)
				{
					into[num] = Math.Max(into[num], val);
				}
				continue;
			}
			for (int j = 0; j < 50; j++)
			{
				if (underPath(j, arg, arg2))
				{
					into[j] = Math.Max(into[j], val);
				}
			}
		}
	}
}
