using System;
using System.Numerics;

namespace ForgeVisual;

public sealed class RigMap
{
	private readonly string?[] _paths = new string[50];

	private static readonly int[] BodyRequired = new int[11]
	{
		0, 1, 2, 4, 5, 7, 11, 12, 15, 16,
		19
	};

	private static readonly int[] ArmsRequired = new int[4] { 11, 12, 15, 16 };

	private static readonly (int From, int To)[] Standing = new(int, int)[5]
	{
		(0, 7),
		(1, 2),
		(2, 3),
		(4, 5),
		(5, 6)
	};

	private const float StandingLimitDegrees = 60f;

	public RigMap Bone(string joint, string path)
	{
		int num = Array.IndexOf(ClipRig.Names, joint);
		if (num < 0)
		{
			throw new ArgumentException("ClipRig has no joint " + joint + ".", "joint");
		}
		if (string.IsNullOrWhiteSpace(path))
		{
			throw new ArgumentException("A bone needs a path.", "path");
		}
		_paths[num] = path;
		return this;
	}

	internal string? PathOf(int joint)
	{
		return _paths[joint];
	}

	public static int[] Required(RigShape shape)
	{
		if (shape != RigShape.Arms)
		{
			return BodyRequired;
		}
		return ArmsRequired;
	}

	public static string Check(bool[] present, Vector3[] rest, RigShape shape)
	{
		string text = "";
		for (int i = 0; i < 50; i++)
		{
			int[] array = JointRetarget.Toward[i];
			foreach (int num in array)
			{
				if (present[i] && present[num])
				{
					if ((rest[num] - rest[i]).Length() < 0.005f)
					{
						text = text + " " + ClipRig.Names[i] + " and " + ClipRig.Names[num] + " rest on one point.";
					}
					break;
				}
			}
		}
		if (shape != 0)
		{
			return text;
		}
		(int, int)[] standing = Standing;
		for (int j = 0; j < standing.Length; j++)
		{
			var (num2, num3) = standing[j];
			if (present[num2] && present[num3])
			{
				float num4 = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(rest[num3] - rest[num2]), ClipRig.RestDirection(num2, num3)), -1f, 1f)) * 180f / (float)Math.PI;
				if (num4 > 60f)
				{
					text = text + " " + ClipRig.Names[num2] + " rests " + num4.ToString("0") + " degrees from where it stands on the rig: the map is wrong or the root is not upright.";
				}
			}
		}
		if (present[1] && present[4] && rest[1].X > rest[4].X)
		{
			text += " leftUpperLeg is on the body's right: the sides are swapped or the root faces backwards.";
		}
		if (present[11] && present[15] && rest[11].X > rest[15].X)
		{
			text += " leftUpperArm is on the body's right: the sides are swapped or the root faces backwards.";
		}
		return text;
	}

	internal static bool FacesBackwards(bool[] present, Vector3[] rest)
	{
		if (present[1] && present[4] && rest[1].X > rest[4].X)
		{
			if (present[11] && present[15])
			{
				return rest[11].X > rest[15].X;
			}
			return true;
		}
		return false;
	}

	internal static void TurnAround(bool[] present, Vector3[] rest, Quaternion[] rotation)
	{
		Quaternion quaternion = new Quaternion(0f, 1f, 0f, 0f);
		for (int i = 0; i < rest.Length; i++)
		{
			if (present[i])
			{
				rest[i] = new Vector3(0f - rest[i].X, rest[i].Y, 0f - rest[i].Z);
				rotation[i] = quaternion * rotation[i];
			}
		}
	}

	internal static void DropBrokenFingers<T>(bool[] present, T?[] bones) where T : class
	{
		int[] array = new int[2] { 20, 35 };
		foreach (int num in array)
		{
			int num2 = 0;
			for (int j = num; j < num + 15; j++)
			{
				if (present[j])
				{
					num2++;
				}
			}
			if ((num2 != 0 && num2 != 15) || 1 == 0)
			{
				for (int k = num; k < num + 15; k++)
				{
					present[k] = false;
					bones[k] = null;
				}
			}
		}
	}
}
