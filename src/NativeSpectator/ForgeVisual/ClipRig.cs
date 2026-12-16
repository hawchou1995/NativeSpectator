using System;
using System.Numerics;

namespace ForgeVisual;

public static class ClipRig
{
	public const int Count = 50;

	public const int BodyCount = 20;

	internal const float ShortestBone = 0.005f;

	public const float HipHeight = 1.04f;

	public static readonly string[] Names = new string[50]
	{
		"hip", "leftUpperLeg", "leftLowerLeg", "leftFoot", "rightUpperLeg", "rightLowerLeg", "rightFoot", "spine0", "spine1", "spine2",
		"leftShoulder", "leftUpperArm", "leftLowerArm", "leftHand", "rightShoulder", "rightUpperArm", "rightLowerArm", "rightHand", "neck", "head",
		"leftThumb1", "leftThumb2", "leftThumb3", "leftIndex1", "leftIndex2", "leftIndex3", "leftMiddle1", "leftMiddle2", "leftMiddle3", "leftRing1",
		"leftRing2", "leftRing3", "leftPinky1", "leftPinky2", "leftPinky3", "rightThumb1", "rightThumb2", "rightThumb3", "rightIndex1", "rightIndex2",
		"rightIndex3", "rightMiddle1", "rightMiddle2", "rightMiddle3", "rightRing1", "rightRing2", "rightRing3", "rightPinky1", "rightPinky2", "rightPinky3"
	};

	internal const int Hip = 0;

	internal const int Spine0 = 7;

	internal const int Spine1 = 8;

	internal const int Spine2 = 9;

	internal const int LeftShoulder = 10;

	internal const int LeftUpperArm = 11;

	internal const int LeftLowerArm = 12;

	internal const int LeftHand = 13;

	internal const int RightShoulder = 14;

	internal const int RightUpperArm = 15;

	internal const int RightLowerArm = 16;

	internal const int RightHand = 17;

	internal const int Neck = 18;

	internal const int Head = 19;

	public static readonly int[] Parent = new int[50]
	{
		-1, 0, 1, 2, 0, 4, 5, 0, 7, 8,
		9, 10, 11, 12, 9, 14, 15, 16, 9, 18,
		13, 20, 21, 13, 23, 24, 13, 26, 27, 13,
		29, 30, 13, 32, 33, 17, 35, 36, 17, 38,
		39, 17, 41, 42, 17, 44, 45, 17, 47, 48
	};

	internal static readonly Quaternion[] Pose = new Quaternion[50]
	{
		Quaternion.Identity,
		new Quaternion(0f, 0f, 0.02617695f, 0.9996573f),
		new Quaternion(0.04361939f, 0f, 0f, 0.9990482f),
		new Quaternion(0.2756374f, 0f, 0f, 0.9612617f),
		new Quaternion(0f, 0f, -0.02617695f, 0.9996573f),
		new Quaternion(0.04361939f, 0f, 0f, 0.9990482f),
		new Quaternion(0.2756374f, 0f, 0f, 0.9612617f),
		Quaternion.Identity,
		Quaternion.Identity,
		Quaternion.Identity,
		Quaternion.Identity,
		new Quaternion(0f, 0f, -0.5446391f, 0.8386706f),
		new Quaternion(0f, -0.199368f, 0f, 0.9799247f),
		new Quaternion(0.004106232f, 0.07835157f, -0.05217462f, 0.9955511f),
		Quaternion.Identity,
		new Quaternion(0f, 0f, 0.5446391f, 0.8386706f),
		new Quaternion(0f, 0.199368f, 0f, 0.9799247f),
		new Quaternion(0.07835157f, 0.004106232f, -0.9955511f, 0.05217462f),
		new Quaternion(0.1736482f, 0f, 0f, 0.9848078f),
		new Quaternion(-0.1736482f, 0f, 0f, 0.9848078f),
		new Quaternion(0.4516838f, 0.2627186f, 0.4430338f, 0.7284791f),
		new Quaternion(-0.06915969f, 0.1302082f, 0.009105047f, 0.9890298f),
		new Quaternion(-0.1564345f, 0f, 0f, 0.9876884f),
		new Quaternion(0.07993007f, 0.6635878f, 0.07648233f, 0.7398735f),
		new Quaternion(0.04361939f, 0f, 0f, 0.9990482f),
		new Quaternion(0.06975647f, 0f, 0f, 0.9975641f),
		new Quaternion(0.08766547f, 0.6894805f, -0.08465756f, 0.7139779f),
		new Quaternion(0.0348995f, 0f, 0f, 0.9993908f),
		new Quaternion(0f, 0f, 0f, 1f),
		new Quaternion(0.08901865f, 0.7250969f, -0.09546082f, 0.6761638f),
		new Quaternion(0.08715574f, 0f, 0f, 0.9961947f),
		new Quaternion(0f, 0f, 0f, 1f),
		new Quaternion(-0.03088048f, 0.7690083f, -0.2114386f, 0.602467f),
		new Quaternion(0.08715574f, 0f, 0f, 0.9961947f),
		new Quaternion(0f, 0f, 0f, 1f),
		new Quaternion(-0.2627186f, -0.4516838f, -0.7284791f, -0.4430338f),
		new Quaternion(-0.06915969f, -0.1302082f, -0.009105047f, 0.9890298f),
		new Quaternion(-0.1564345f, 0f, 0f, 0.9876884f),
		new Quaternion(-0.6635879f, -0.07993009f, -0.7398736f, -0.0764823f),
		new Quaternion(0.04361939f, 0f, 0f, 0.9990482f),
		new Quaternion(0.06975647f, 0f, 0f, 0.9975641f),
		new Quaternion(-0.6894805f, -0.08766547f, -0.7139779f, 0.08465756f),
		new Quaternion(0.0348995f, 0f, 0f, 0.9993908f),
		new Quaternion(0f, 0f, 0f, 1f),
		new Quaternion(0.7250969f, 0.08901865f, 0.6761638f, -0.09546082f),
		new Quaternion(0.08715574f, 0f, 0f, 0.9961947f),
		new Quaternion(0f, 0f, 0f, 1f),
		new Quaternion(0.7690083f, -0.03088048f, 0.602467f, -0.2114386f),
		new Quaternion(0.08715574f, 0f, 0f, 0.9961947f),
		new Quaternion(0f, 0f, 0f, 1f)
	};

	internal static readonly Vector3[] Offset = new Vector3[50]
	{
		new Vector3(0f, 1.04f, 0f),
		new Vector3(0.09999999f, 0f, 0f),
		new Vector3(0f, -0.49f, 0f),
		new Vector3(0f, -0.44f, 0f),
		new Vector3(-0.09999999f, 0f, 0f),
		new Vector3(0f, -0.49f, 0f),
		new Vector3(0f, -0.44f, 0f),
		new Vector3(0f, 0.11f, 0f),
		new Vector3(0f, 0.11f, 0f),
		new Vector3(0f, 0.11f, 0f),
		new Vector3(0.03f, 0.19f, 0f),
		new Vector3(0.18f, 0f, 0f),
		new Vector3(0.33f, 0f, 0f),
		new Vector3(0.29f, 0f, 0f),
		new Vector3(-0.03f, 0.19f, 0f),
		new Vector3(-0.18f, 0f, 0f),
		new Vector3(-0.33f, 0f, 0f),
		new Vector3(-0.29f, 0f, 0f),
		new Vector3(0f, 0.275f, 0.02499937f),
		new Vector3(0f, 0.1f, 0f),
		new Vector3(0.042f, -0.013f, 0.027f),
		new Vector3(-2.531308E-16f, 6.772361E-17f, 0.056f),
		new Vector3(-6.723788E-17f, -1.681988E-16f, 0.041f),
		new Vector3(0.1097946f, -0.01f, 0.04661564f),
		new Vector3(-7.549517E-17f, -1.512679E-16f, 0.06f),
		new Vector3(1.110223E-16f, -1.89293E-16f, 0.036f),
		new Vector3(0.12421f, -1.421085E-16f, 0.0170297f),
		new Vector3(-1.140754E-16f, -1.528573E-16f, 0.056f),
		new Vector3(-4.996003E-17f, -2.63678E-18f, 0.038f),
		new Vector3(0.1198904f, 0f, -0.01013904f),
		new Vector3(5.884182E-17f, -3.406997E-17f, 0.055f),
		new Vector3(-3.330669E-18f, 2.987194E-17f, 0.032f),
		new Vector3(0.1102943f, 0.0004419575f, -0.0334068f),
		new Vector3(1.873501E-17f, 1.022533E-16f, 0.044f),
		new Vector3(1.582068E-17f, -2.252105E-17f, 0.025f),
		new Vector3(0.042f, 0.013f, 0.027f),
		new Vector3(-3.308465E-16f, 8.326673E-17f, 0.056f),
		new Vector3(-8.049117E-17f, -1.64313E-16f, 0.041f),
		new Vector3(0.1097946f, 0.01f, 0.04661564f),
		new Vector3(7.105427E-17f, -1.421085E-16f, 0.06f),
		new Vector3(-2.220446E-17f, 1.609823E-17f, 0.036f),
		new Vector3(0.12421f, 2.842171E-16f, 0.0170297f),
		new Vector3(1.04361E-16f, -2.332856E-16f, 0.056f),
		new Vector3(2.442491E-17f, -5.310335E-16f, 0.038f),
		new Vector3(0.1198904f, -1.421085E-16f, -0.01013904f),
		new Vector3(1.421085E-16f, -2.131628E-16f, 0.055f),
		new Vector3(-3.552714E-17f, -4.973799E-16f, 0.032f),
		new Vector3(0.1102943f, -0.0004419575f, -0.0334068f),
		new Vector3(5.828671E-18f, -2.206568E-17f, 0.044f),
		new Vector3(1.100509E-16f, -1.351697E-16f, 0.025f)
	};

	internal static readonly Quaternion[] RestWorld = BuildRestWorld();

	internal static readonly Quaternion[] RestWorldInverse = Array.ConvertAll(RestWorld, Quaternion.Inverse);

	private static readonly Vector3[] RestPosition = BuildRestPosition();

	public static readonly float LegHeight = 1.04f - (RestPosition[3].Y + RestPosition[6].Y) / 2f;

	private static Vector3[] BuildRestPosition()
	{
		Vector3[] array = new Vector3[50];
		for (int i = 0; i < 50; i++)
		{
			array[i] = ((Parent[i] < 0) ? Offset[i] : (array[Parent[i]] + Vector3.Transform(Offset[i], RestWorld[Parent[i]])));
		}
		return array;
	}

	internal static Vector3 RestPoint(int joint)
	{
		Vector3 vector = RestPosition[joint];
		return new Vector3(0f - vector.X, vector.Y, vector.Z);
	}

	public static Vector3 RestDirection(int from, int to)
	{
		Vector3 vector = Vector3.Normalize(RestPosition[to] - RestPosition[from]);
		return new Vector3(0f - vector.X, vector.Y, vector.Z);
	}

	private static Quaternion[] BuildRestWorld()
	{
		Quaternion[] array = new Quaternion[50];
		for (int i = 0; i < 50; i++)
		{
			array[i] = ((Parent[i] < 0) ? Pose[i] : Quaternion.Normalize(array[Parent[i]] * Pose[i]));
		}
		return array;
	}

	internal static Quaternion Mirror(Quaternion q)
	{
		return new Quaternion(q.X, 0f - q.Y, 0f - q.Z, q.W);
	}
}
