using System;

namespace ForgeAudio;

internal sealed class DistanceCurve
{
	internal enum Kind
	{
		Linear,
		Log,
		Points
	}

	internal Kind Shape;

	internal float[] Distances = Array.Empty<float>();

	internal float[] Gains = Array.Empty<float>();

	internal float Evaluate(float distance, float near, float far, bool cull)
	{
		if (cull && distance >= far)
		{
			return 0f;
		}
		if (distance <= near)
		{
			if (Shape != Kind.Points)
			{
				return 1f;
			}
			return PointGain(distance);
		}
		switch (Shape)
		{
		case Kind.Log:
		{
			float num = near / far;
			return Math.Clamp((near / distance - num) / (1f - num), 0f, 1f);
		}
		case Kind.Points:
			return PointGain(distance);
		default:
			if (!(distance >= far))
			{
				return 1f - (distance - near) / (far - near);
			}
			return 0f;
		}
	}

	private float PointGain(float distance)
	{
		if (distance <= Distances[0])
		{
			return Gains[0];
		}
		for (int i = 1; i < Distances.Length; i++)
		{
			if (!(distance > Distances[i]))
			{
				float num = (distance - Distances[i - 1]) / (Distances[i] - Distances[i - 1]);
				return Gains[i - 1] + (Gains[i] - Gains[i - 1]) * num;
			}
		}
		return Gains[^1];
	}
}
