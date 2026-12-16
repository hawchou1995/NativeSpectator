using System;
using System.Collections.Generic;
using System.Numerics;

namespace ForgeVisual;

public static class HumanRig
{
	private static readonly int[][] Down = new int[20][]
	{
		new int[4] { 7, 8, 18, 19 },
		new int[2] { 2, 3 },
		new int[1] { 3 },
		Array.Empty<int>(),
		new int[2] { 5, 6 },
		new int[1] { 6 },
		Array.Empty<int>(),
		new int[3] { 8, 18, 19 },
		new int[2] { 18, 19 },
		new int[2] { 18, 19 },
		new int[3] { 11, 12, 13 },
		new int[2] { 12, 13 },
		new int[1] { 13 },
		Array.Empty<int>(),
		new int[3] { 15, 16, 17 },
		new int[2] { 16, 17 },
		new int[1] { 17 },
		Array.Empty<int>(),
		new int[1] { 19 },
		Array.Empty<int>()
	};

	private static readonly BodyBone[] Body = new BodyBone[20]
	{
		BodyBone.Hips,
		BodyBone.LeftUpperLeg,
		BodyBone.LeftLowerLeg,
		BodyBone.LeftFoot,
		BodyBone.RightUpperLeg,
		BodyBone.RightLowerLeg,
		BodyBone.RightFoot,
		BodyBone.Spine,
		BodyBone.Chest,
		BodyBone.UpperChest,
		BodyBone.LeftShoulder,
		BodyBone.LeftUpperArm,
		BodyBone.LeftLowerArm,
		BodyBone.LeftHand,
		BodyBone.RightShoulder,
		BodyBone.RightUpperArm,
		BodyBone.RightLowerArm,
		BodyBone.RightHand,
		BodyBone.Neck,
		BodyBone.Head
	};

	private static readonly bool[] Optional = new bool[20]
	{
		false, false, false, false, false, false, false, false, false, true,
		true, false, false, false, true, false, false, false, false, false
	};

	public static readonly PoseReach[] ArmReach = new PoseReach[2]
	{
		new PoseReach(11, 12, 13),
		new PoseReach(15, 16, 17)
	};

	public static PoseLink[] Links(IReadOnlyList<string?> bones)
	{
		return Links(bones, null);
	}

	public static PoseLink[] Links(IReadOnlyList<string?> bones, IReadOnlyList<Vector3>? rest)
	{
		IReadOnlyList<string?> bones2 = bones;
		IReadOnlyList<Vector3> rest2 = rest;
		if (bones2.Count != 50)
		{
			throw new ArgumentException("one bone per ClipRig joint, " + 50 + " in all", "bones");
		}
		if (rest2 != null && rest2.Count != 50)
		{
			throw new ArgumentException("one rest position per ClipRig joint, " + 50 + " in all", "rest");
		}
		if (bones2[0] == null)
		{
			throw new ArgumentException("the joint hip has no bone: the model's root follows the body's hips, so one bone must stand for them", "bones");
		}
		bool[] has = new bool[50];
		for (int i = 0; i < 20; i++)
		{
			has[i] = bones2[i] != null;
		}
		for (int k = 20; k < 50; k++)
		{
			has[k] = bones2[k] != null && has[ClipRig.Parent[k]];
		}
		PoseLink[] array = new PoseLink[50];
		for (int l = 0; l < 20; l++)
		{
			bool flag = Optional[l] || !has[l];
			int num = -1;
			int num2 = -1;
			int[] array2 = Down[l];
			foreach (int num3 in array2)
			{
				if (Points(l, num3))
				{
					num = num3;
					break;
				}
			}
			if ((l == 13 || l == 17) ? true : false)
			{
				num2 = (Points(l, l - 1) ? (l - 1) : (Points(l, l - 2) ? (l - 2) : (-1)));
			}
			PoseLink[] array3 = array;
			int m = l;
			string model = Name(l);
			BodyBone body = Body[l];
			int toward = num;
			int from = num2;
			bool flag2 = (uint)(l - 8) <= 1u;
			BodyBone? towardBody = ((flag2 && num == 18) ? new BodyBone?(BodyBone.Neck) : null);
			bool optional = flag;
			array3[m] = new PoseLink(model, body, toward, from, null, towardBody, null, optional);
		}
		for (int n = 20; n < 50; n++)
		{
			int num4 = -1;
			int num5 = ClipRig.Parent[n];
			while (num4 < 0)
			{
				if (Points(n, num5))
				{
					num4 = num5;
				}
				if (num5 < 20)
				{
					break;
				}
				num5 = ClipRig.Parent[num5];
			}
			array[n] = new PoseLink(Name(n), (BodyBone)(24 + n - 20), -1, num4, null, null, null, optional: true);
		}
		return array;
		string Name(int j)
		{
			if (!has[j])
			{
				return "\0" + ClipRig.Names[j];
			}
			return bones2[j];
		}
		bool Points(int j, int at)
		{
			if (has[at])
			{
				if (rest2 != null)
				{
					return (rest2[at] - rest2[j]).Length() >= 0.005f;
				}
				return true;
			}
			return false;
		}
	}

	public static string[] Unposed(IReadOnlyList<PoseLink> links, bool optional = true)
	{
		List<string> list = new List<string>();
		for (int i = 0; i < links.Count && i < 50; i++)
		{
			if (links[i].Model[0] == '\0' && (optional || i >= 20 || !Optional[i]))
			{
				list.Add(ClipRig.Names[i]);
			}
		}
		return list.ToArray();
	}

	public static WearBone[] ArmWear(IReadOnlyList<string?> bones)
	{
		return ArmWear(bones, null);
	}

	public static WearBone[] ArmWear(IReadOnlyList<string?> bones, IReadOnlyList<Vector3>? rest)
	{
		PoseLink[] array = Links(bones, rest);
		if (array[11].Model[0] == '\0' || array[15].Model[0] == '\0')
		{
			return Array.Empty<WearBone>();
		}
		List<WearBone> list = new List<WearBone>
		{
			new WearBone(array[0].Model, BodyBone.Hips, worn: false)
		};
		int[] array2 = new int[6] { 11, 12, 13, 15, 16, 17 };
		foreach (int num in array2)
		{
			if (array[num].Model[0] != 0)
			{
				list.Add(new WearBone(array[num].Model, Body[num], worn: true, (num < 14) ? BodyMeasure.LeftArm : BodyMeasure.RightArm));
			}
		}
		for (int j = 0; j < 30; j++)
		{
			int num2 = 20 + j;
			if (array[num2].Model[0] != 0)
			{
				list.Add(new WearBone(array[num2].Model, array[num2].Body, worn: true, (j < 15) ? BodyMeasure.LeftArm : BodyMeasure.RightArm));
			}
		}
		return list.ToArray();
	}
}
