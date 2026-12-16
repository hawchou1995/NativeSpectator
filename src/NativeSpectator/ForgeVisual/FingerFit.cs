using System;
using System.Collections.Generic;
using System.Numerics;

namespace ForgeVisual;

public static class FingerFit
{
	public const float ThinnestRatio = 0.4f;

	public const float ThickestRatio = 1.25f;

	public const float Share = 0.3f;

	public const float MostTurn = (float)Math.PI / 6f;

	private static readonly float[] GloveRadius = new float[15]
	{
		0f, 0.0202f, 0.0158f, 0.0199f, 0.0156f, 0.0123f, 0.0198f, 0.0165f, 0.0148f, 0.0195f,
		0.0146f, 0.012f, 0.0178f, 0.0145f, 0.0117f
	};

	private static readonly float[] GloveLength = new float[15]
	{
		0.056f, 0.041f, 0.045f, 0.06f, 0.036f, 0.04f, 0.056f, 0.038f, 0.042f, 0.055f,
		0.032f, 0.04f, 0.044f, 0.025f, 0.032f
	};

	public static bool Fits(int joint)
	{
		if ((uint)joint < 15u)
		{
			return GloveRadius[joint] > 0f;
		}
		return false;
	}

	public static float GloveRatio(int joint, float radius)
	{
		if (!Fits(joint) || !(radius > 0f))
		{
			return 0f;
		}
		return radius / GloveRadius[joint];
	}

	public static float OwnRatio(int joint, float radius, float length)
	{
		if (!Fits(joint) || !(radius > 0f) || !(length > 0f))
		{
			return 0f;
		}
		return radius / length / (GloveRadius[joint] / GloveLength[joint]);
	}

	public static float Bounded(float ratio)
	{
		if (!(ratio > 0f))
		{
			return 1f;
		}
		return Math.Clamp(ratio, 0.4f, 1.25f);
	}

	public static float Gap(int joint, float radius, float ratio)
	{
		if (!Fits(joint) || !(radius > 0f) || !(ratio > 0f))
		{
			return 0f;
		}
		return 0.3f * radius * (1f / Bounded(ratio) - 1f);
	}

	public static bool Pads(ReadOnlySpan<Vector3> at, ReadOnlySpan<Quaternion> turn, ReadOnlySpan<float> tip, Span<Vector3> lever, Span<Vector3> normal)
	{
		if (at.Length < 15 || turn.Length < 15 || tip.Length < 15 || lever.Length < 15 || normal.Length < 15)
		{
			throw new ArgumentException("A position, a rotation, a length, a lever and a normal per joint of the hand.");
		}
		Vector3 value = at[3] - at[12];
		if (!(value.LengthSquared() > 1E-10f))
		{
			return false;
		}
		value = Vector3.Normalize(value);
		Span<Vector3> span = stackalloc Vector3[15];
		for (int i = 0; i < 15; i++)
		{
			Vector3 obj;
			if (i % 3 >= 2)
			{
				Vector3 value2 = Vector3.Transform(Vector3.Transform(at[i] - at[i - 1], Quaternion.Inverse(turn[i - 1])), turn[i]);
				obj = ((value2.LengthSquared() > 1E-12f) ? (Vector3.Normalize(value2) * tip[i]) : Vector3.Zero);
			}
			else
			{
				obj = at[i + 1] - at[i];
			}
			Vector3 vector = obj;
			span[i] = (float.IsFinite(vector.X) ? vector : Vector3.Zero);
		}
		float num = 0f;
		for (int j = 1; j < 5; j++)
		{
			Vector3 vector2 = at[3 * j + 2] - at[3 * j];
			if (float.IsFinite(vector2.X))
			{
				num += Vector3.Dot(vector2, Vector3.Cross(value, span[3 * j]));
			}
		}
		if (MathF.Abs(num) < 0.004f)
		{
			return false;
		}
		for (int k = 0; k < 15; k++)
		{
			Vector3 vector3 = ((span[k].LengthSquared() > 1E-12f) ? Vector3.Normalize(span[k]) : Vector3.Zero);
			Vector3 vector4 = ((k < 3) ? (at[3] - (at[k] + span[k] * 0.5f)) : (MathF.Sign(num) * Vector3.Cross(value, vector3)));
			vector4 -= vector3 * Vector3.Dot(vector4, vector3);
			Quaternion rotation = Quaternion.Inverse(turn[k]);
			lever[k] = Vector3.Transform(span[k], rotation);
			normal[k] = ((vector3 == Vector3.Zero || !(vector4.LengthSquared() > 1E-12f)) ? Vector3.Zero : Vector3.Transform(Vector3.Normalize(vector4), rotation));
		}
		return true;
	}

	public static void Reach(ReadOnlySpan<Vector3> at, ReadOnlySpan<Quaternion> turn, Quaternion parent, ReadOnlySpan<Vector3> lever, ReadOnlySpan<Vector3> normal, ReadOnlySpan<float> gap, int first, Span<Quaternion> local)
	{
		Quaternion value = parent;
		Quaternion quaternion = parent;
		Vector3 vector = at[0];
		for (int i = 0; i < 3; i++)
		{
			Quaternion quaternion2 = quaternion * (Quaternion.Inverse(value) * turn[i]);
			if (i >= first && gap[i] != 0f && normal[i] != Vector3.Zero)
			{
				Vector3 from = Vector3.Transform(lever[i], quaternion2);
				Vector3 to = at[i] + Vector3.Transform(lever[i] + normal[i] * gap[i], turn[i]) - vector;
				quaternion2 = Shortest(from, to) * quaternion2;
			}
			local[i] = Quaternion.Inverse(quaternion) * quaternion2;
			if (i < 2)
			{
				vector += Vector3.Transform(Vector3.Transform(at[i + 1] - at[i], Quaternion.Inverse(turn[i])), quaternion2);
			}
			Quaternion quaternion3 = turn[i];
			quaternion = quaternion2;
			value = quaternion3;
		}
	}

	private static Quaternion Shortest(Vector3 from, Vector3 to)
	{
		if (from.LengthSquared() < 1E-14f || to.LengthSquared() < 1E-14f)
		{
			return Quaternion.Identity;
		}
		Vector3 vector = Vector3.Normalize(from);
		to = Vector3.Normalize(to);
		from = vector;
		Vector3 vector2 = Vector3.Cross(from, to);
		float num = vector2.Length();
		if (num < 1E-07f)
		{
			return Quaternion.Identity;
		}
		float angle = MathF.Min(MathF.Atan2(num, Vector3.Dot(from, to)), (float)Math.PI / 6f);
		return Quaternion.CreateFromAxisAngle(vector2 / num, angle);
	}

	public static void Measure(ReadOnlySpan<Vector3> vertices, ReadOnlySpan<int> bone, ReadOnlySpan<int> jointBone, ReadOnlySpan<Vector3> at, ReadOnlySpan<Vector3> next, ReadOnlySpan<Vector3> along, Span<float> radius, Span<float> length)
	{
		int length2 = jointBone.Length;
		if (at.Length < length2 || next.Length < length2 || along.Length < length2 || radius.Length < length2 || length.Length < length2)
		{
			throw new ArgumentException("A position, a next position, a direction, a radius and a length per joint.");
		}
		if (bone.Length < vertices.Length)
		{
			throw new ArgumentException("A bone per vertex.", "bone");
		}
		Dictionary<int, int> dictionary = new Dictionary<int, int>();
		for (int i = 0; i < length2; i++)
		{
			if (jointBone[i] >= 0)
			{
				dictionary.TryAdd(jointBone[i], i);
			}
		}
		List<float>[] array = new List<float>[length2];
		List<float>[] array2 = new List<float>[length2];
		Vector3[] array3 = new Vector3[length2];
		float[] array4 = new float[length2];
		for (int j = 0; j < length2; j++)
		{
			array[j] = new List<float>();
			array2[j] = new List<float>();
			bool flag = float.IsNaN(next[j].X);
			Vector3 value = (flag ? along[j] : (next[j] - at[j]));
			array4[j] = (flag ? float.PositiveInfinity : value.Length());
			array3[j] = ((value.LengthSquared() > 1E-12f) ? Vector3.Normalize(value) : Vector3.Zero);
		}
		for (int k = 0; k < vertices.Length; k++)
		{
			if (bone[k] >= 0 && dictionary.TryGetValue(bone[k], out var value2) && !(array3[value2] == Vector3.Zero))
			{
				Vector3 vector = vertices[k] - at[value2];
				float num = Vector3.Dot(vector, array3[value2]);
				if (!(num < 0f) && !(num > array4[value2]))
				{
					array[value2].Add((vector - array3[value2] * num).Length());
					array2[value2].Add(num);
				}
			}
		}
		for (int l = 0; l < length2; l++)
		{
			if (array[l].Count < 5)
			{
				radius[l] = (length[l] = 0f);
				continue;
			}
			array[l].Sort();
			radius[l] = array[l][array[l].Count / 2];
			if (!float.IsInfinity(array4[l]))
			{
				length[l] = array4[l];
				continue;
			}
			array2[l].Sort();
			length[l] = array2[l][(int)((float)array2[l].Count * 0.9f)];
		}
	}
}
