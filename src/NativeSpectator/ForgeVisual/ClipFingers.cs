using System;
using System.Numerics;

namespace ForgeVisual;

public static class ClipFingers
{
	private static readonly float[] Finger = new float[3] { 80f, 95f, 60f };

	private static readonly float[] Thumb = new float[3] { 20f, 40f, 55f };

	private static readonly float[] FingerRange = new float[3] { 90f, 110f, 80f };

	private static readonly float[] ThumbRange = new float[3] { 45f, 60f, 80f };

	private const float Spread = (float)Math.PI / 3f;

	private const float Opposed = (float)Math.PI * 2f / 9f;

	private const float Splayed = (float)Math.PI / 6f;

	internal static float Whole(int finger, int joint)
	{
		if (finger != 0)
		{
			return Finger[joint];
		}
		return Thumb[joint];
	}

	internal static float Range(int finger, int joint)
	{
		if (finger != 0)
		{
			return FingerRange[joint];
		}
		return ThumbRange[joint];
	}

	public static void Turns(bool right, Quaternion hand, in FingerBend bend, Span<Quaternion> into)
	{
		if (into.Length < 15)
		{
			throw new ArgumentException("Room for the 15 finger joints of a hand.", "into");
		}
		int num = (right ? 17 : 13);
		int num2 = (right ? 35 : 20);
		Quaternion quaternion = Quaternion.Normalize(ClipRig.Mirror(hand) * ClipRig.RestWorld[num]);
		for (int i = 0; i < 5; i++)
		{
			Quaternion quaternion2 = quaternion;
			for (int j = 0; j < 3; j++)
			{
				int num3 = num2 + i * 3 + j;
				float num4 = (bend.ByJoint ? (Range(i, j) * bend.Joint(i, j)) : (Whole(i, j) * bend[i]));
				quaternion2 *= ClipRig.Pose[num3];
				if (i == 0 && j == 0 && (bend.Spread > 0f || bend.Oppose > 0f))
				{
					quaternion2 = quaternion2 * Quaternion.CreateFromAxisAngle(-Vector3.UnitY, (right ? (-(float)Math.PI / 3f) : ((float)Math.PI / 3f)) * bend.Spread) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (right ? ((float)Math.PI * -2f / 9f) : ((float)Math.PI * 2f / 9f)) * bend.Oppose);
				}
				if (i > 0 && j == 0 && bend.Splay(i) != 0f)
				{
					quaternion2 *= Quaternion.CreateFromAxisAngle(Vector3.UnitY, (right ? ((float)Math.PI / 6f) : (-(float)Math.PI / 6f)) * bend.Splay(i));
				}
				quaternion2 = Quaternion.Normalize(quaternion2 * Quaternion.CreateFromAxisAngle(Vector3.UnitX, num4 * (float)Math.PI / 180f));
				into[i * 3 + j] = ClipRig.Mirror(Quaternion.Normalize(quaternion2 * ClipRig.RestWorldInverse[num3]));
			}
		}
	}

	public static float Read(bool right, ReadOnlySpan<Quaternion> turns, Span<float> joints, Span<float> splay, out float spread, out float oppose)
	{
		if (turns.Length < 15 || joints.Length < 15 || splay.Length < 4)
		{
			throw new ArgumentException("The 15 finger joints of a hand and its four fingers.");
		}
		int num = (right ? 17 : 13);
		int num2 = (right ? 35 : 20);
		spread = 0f;
		oppose = 0f;
		float off = 0f;
		for (int i = 0; i < 5; i++)
		{
			Quaternion quaternion = ClipRig.RestWorld[num];
			for (int j = 0; j < 3; j++)
			{
				int num3 = num2 + i * 3 + j;
				Quaternion quaternion2 = Quaternion.Normalize(ClipRig.Mirror(turns[i * 3 + j]) * ClipRig.RestWorld[num3]);
				Matrix4x4 matrix4x = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(Quaternion.Inverse(quaternion * ClipRig.Pose[num3]) * quaternion2));
				float num4 = MathF.Atan2(0f - matrix4x.M13, matrix4x.M11);
				float num5 = MathF.Asin(Math.Clamp(matrix4x.M12, -1f, 1f));
				float num6 = MathF.Atan2(0f - matrix4x.M32, matrix4x.M22);
				joints[i * 3 + j] = Cut(num6 * (180f / (float)Math.PI) / Range(i, j), 0f, Range(i, j));
				if (i == 0 && j == 0)
				{
					spread = Cut((right ? num4 : (0f - num4)) / ((float)Math.PI / 3f), 0f, 60f);
					oppose = Cut((right ? (0f - num5) : num5) / ((float)Math.PI * 2f / 9f), 0f, 40f);
				}
				else if (j == 0)
				{
					splay[i - 1] = Cut((right ? num4 : (0f - num4)) / ((float)Math.PI / 6f), -1f, 30f);
					off = MathF.Max(off, MathF.Abs(num5) * (180f / (float)Math.PI));
				}
				else
				{
					off = MathF.Max(off, MathF.Max(MathF.Abs(num4), MathF.Abs(num5)) * (180f / (float)Math.PI));
				}
				quaternion = quaternion2;
			}
		}
		return off;
		float Cut(float value, float lo, float unit)
		{
			float num7 = Math.Clamp(value, lo, 1f);
			off = MathF.Max(off, MathF.Abs(value - num7) * unit);
			return num7;
		}
	}
}
