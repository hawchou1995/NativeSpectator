using System;

namespace ForgeCore;

internal static class StandSpots
{
	private static readonly float[] Tries = new float[21]
	{
		0f, -1f, 1f, -0.71f, -0.71f, 1f, 0.71f, -0.71f, 1f, -1f,
		0f, 1f, 1f, 0f, 1f, 0f, -1f, 1.5f, 0f, 1f,
		1.2f
	};

	public static int Count => Tries.Length / 3;

	public static void Offset(int index, float yawDegrees, float clearance, bool preferBehind, out float x, out float z)
	{
		if ((uint)index >= (uint)Count)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		float num = Tries[index * 3 + 2] * clearance;
		float num2 = Tries[index * 3] * num;
		float num3 = Tries[index * 3 + 1] * num * (preferBehind ? 1f : (-1f));
		float x2 = yawDegrees * ((float)Math.PI / 180f);
		float num4 = MathF.Sin(x2);
		float num5 = MathF.Cos(x2);
		x = num2 * num5 + num3 * num4;
		z = (0f - num2) * num4 + num3 * num5;
	}
}
