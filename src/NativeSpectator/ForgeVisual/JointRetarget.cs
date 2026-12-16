using System;
using System.Numerics;

namespace ForgeVisual;

internal static class JointRetarget
{
	internal static readonly int[][] Toward = new int[50][]
	{
		new int[1] { 7 },
		new int[1] { 2 },
		new int[1] { 3 },
		Array.Empty<int>(),
		new int[1] { 5 },
		new int[1] { 6 },
		Array.Empty<int>(),
		new int[3] { 8, 9, 18 },
		new int[2] { 9, 18 },
		new int[1] { 18 },
		new int[1] { 11 },
		new int[1] { 12 },
		new int[1] { 13 },
		Array.Empty<int>(),
		new int[1] { 15 },
		new int[1] { 16 },
		new int[1] { 17 },
		Array.Empty<int>(),
		new int[1] { 19 },
		Array.Empty<int>(),
		new int[1] { 21 },
		new int[1] { 22 },
		Array.Empty<int>(),
		new int[1] { 24 },
		new int[1] { 25 },
		Array.Empty<int>(),
		new int[1] { 27 },
		new int[1] { 28 },
		Array.Empty<int>(),
		new int[1] { 30 },
		new int[1] { 31 },
		Array.Empty<int>(),
		new int[1] { 33 },
		new int[1] { 34 },
		Array.Empty<int>(),
		new int[1] { 36 },
		new int[1] { 37 },
		Array.Empty<int>(),
		new int[1] { 39 },
		new int[1] { 40 },
		Array.Empty<int>(),
		new int[1] { 42 },
		new int[1] { 43 },
		Array.Empty<int>(),
		new int[1] { 45 },
		new int[1] { 46 },
		Array.Empty<int>(),
		new int[1] { 48 },
		new int[1] { 49 },
		Array.Empty<int>()
	};

	private const float MaxWristBend = (float)Math.PI / 3f;

	internal static Quaternion[] Aligned(bool[] present, Vector3[] restPosition, Quaternion[] restRotation)
	{
		Quaternion[] array = new Quaternion[50];
		Quaternion[] array2 = new Quaternion[50];
		for (int i = 0; i < 50; i++)
		{
			array2[i] = Quaternion.Identity;
			array[i] = Quaternion.Identity;
			if (!present[i])
			{
				continue;
			}
			if ((i == 13 || i == 17) ? true : false)
			{
				var (num, num2, num3) = Palm(i, present);
				if (num >= 0)
				{
					array2[i] = Quaternion.Normalize(PalmFrame(ClipRig.RestPoint(num) - ClipRig.RestPoint(i), ClipRig.RestPoint(num2) - ClipRig.RestPoint(num3)) * Quaternion.Inverse(PalmFrame(restPosition[num] - restPosition[i], restPosition[num2] - restPosition[num3])));
					goto IL_0193;
				}
			}
			if ((i == 13 || i == 17) ? true : false)
			{
				array2[i] = BareHand(i, array2[ClipRig.Parent[i]], restPosition, restRotation);
			}
			else if (Toward[i].Length == 0)
			{
				if (ClipRig.Parent[i] >= 0)
				{
					array2[i] = array2[ClipRig.Parent[i]];
				}
			}
			else
			{
				int[] array3 = Toward[i];
				foreach (int num4 in array3)
				{
					if (present[num4])
					{
						array2[i] = BodyMath.FromTo(restPosition[num4] - restPosition[i], ClipRig.RestDirection(i, num4));
						break;
					}
				}
			}
			goto IL_0193;
			IL_0193:
			array[i] = array2[i] * restRotation[i];
		}
		return array;
	}

	private static Quaternion BareHand(int hand, Quaternion forearmSwing, Vector3[] restPosition, Quaternion[] restRotation)
	{
		int num = ClipRig.Parent[hand];
		Vector3 vector = Vector3.Normalize(restPosition[hand] - restPosition[num]);
		Vector3 vector2 = Vector3.Transform(Vector3.Transform(vector, Quaternion.Inverse(restRotation[num])), restRotation[hand]);
		if (Vector3.Dot(vector2, vector) < MathF.Cos((float)Math.PI / 3f))
		{
			vector2 = vector;
		}
		int to = ((hand == 13) ? 20 : 35) + 6;
		return Quaternion.Normalize(BodyMath.FromTo(Vector3.Transform(vector2, forearmSwing), ClipRig.RestDirection(hand, to)) * forearmSwing);
	}

	private static (int Middle, int Index, int Pinky) Palm(int hand, bool[] present)
	{
		int num = ((hand == 13) ? 20 : 35);
		int num2 = num + 3;
		int num3 = num + 6;
		int num4 = num + 12;
		int num5 = num3;
		int num6 = num2;
		if (!present[num6] || !present[num5] || !present[num4])
		{
			return (Middle: -1, Index: -1, Pinky: -1);
		}
		return (Middle: num5, Index: num6, Pinky: num4);
	}

	private static Quaternion PalmFrame(Vector3 aim, Vector3 knuckles)
	{
		Vector3 vector = Vector3.Normalize(aim);
		Vector3 vector2 = Vector3.Normalize(knuckles - vector * Vector3.Dot(knuckles, vector));
		Vector3 vector3 = Vector3.Cross(vector2, vector);
		return Quaternion.CreateFromRotationMatrix(new Matrix4x4(vector2.X, vector2.Y, vector2.Z, 0f, vector.X, vector.Y, vector.Z, 0f, vector3.X, vector3.Y, vector3.Z, 0f, 0f, 0f, 0f, 1f));
	}
}
