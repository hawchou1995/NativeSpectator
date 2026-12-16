using System;
using System.Collections.Generic;
using System.Numerics;

namespace ForgeVisual;

internal static class PoseSolver
{
	internal static string? Validate(IReadOnlyList<PoseLink> links)
	{
		if (links == null || links.Count == 0)
		{
			return "no links";
		}
		for (int i = 0; i < links.Count; i++)
		{
			PoseLink poseLink = links[i];
			if (string.IsNullOrEmpty(poseLink.Model))
			{
				return "link " + i + " names no model bone";
			}
			if (poseLink.Toward >= 0 && poseLink.From >= 0)
			{
				return "link " + i + " (" + poseLink.Model + ") has both a toward and a from";
			}
			if (poseLink.Toward == i || poseLink.From == i)
			{
				return "link " + i + " (" + poseLink.Model + ") points at itself";
			}
			if (poseLink.Toward >= links.Count || poseLink.From >= links.Count || poseLink.Toward < -1 || poseLink.From < -1)
			{
				return "link " + i + " (" + poseLink.Model + ") points outside the " + links.Count + " links";
			}
			for (int j = 0; j < i; j++)
			{
				if (links[j].Model == poseLink.Model)
				{
					return "model bone " + poseLink.Model + " is listed twice";
				}
			}
		}
		for (int k = 0; k < links.Count; k++)
		{
			PoseLink poseLink2 = links[k];
			if (!poseLink2.Optional && ((poseLink2.Toward >= 0 && links[poseLink2.Toward].Optional) || (poseLink2.From >= 0 && links[poseLink2.From].Optional)))
			{
				return "link " + k + " (" + poseLink2.Model + ") is not optional but points at an optional link";
			}
		}
		return null;
	}

	internal static bool[] Skipped(IReadOnlyList<PoseLink> links, bool[] absent)
	{
		bool[] array = (bool[])absent.Clone();
		bool flag = true;
		while (flag)
		{
			flag = false;
			for (int i = 0; i < array.Length; i++)
			{
				PoseLink poseLink = links[i];
				if (!array[i] && poseLink.Optional && ((poseLink.Toward >= 0 && array[poseLink.Toward]) || (poseLink.From >= 0 && array[poseLink.From])))
				{
					array[i] = true;
					flag = true;
				}
			}
		}
		return array;
	}

	internal static Quaternion[] Unframe(IReadOnlyList<PoseLink> links, Vector3[] position, Quaternion[] rotation)
	{
		Quaternion[] array = new Quaternion[links.Count];
		for (int i = 0; i < links.Count; i++)
		{
			PoseLink poseLink = links[i];
			Vector3 along = ((poseLink.Toward >= 0) ? (position[poseLink.Toward] - position[i]) : ((poseLink.From >= 0) ? (position[i] - position[poseLink.From]) : Vector3.Zero));
			array[i] = Quaternion.Inverse(BodyMath.BoneFrame(along)) * rotation[i];
		}
		return array;
	}

	internal static Quaternion[] Correct(IReadOnlyList<PoseLink> links, Vector3[] position, Quaternion[] rotation, Vector3?[] toward, Quaternion[] unframe)
	{
		Quaternion[] array = new Quaternion[links.Count];
		for (int i = 0; i < links.Count; i++)
		{
			PoseLink poseLink = links[i];
			Vector3 along = Vector3.Zero;
			if (poseLink.Toward >= 0)
			{
				along = (toward[i] ?? position[poseLink.Toward]) - position[i];
			}
			else if (poseLink.From >= 0)
			{
				along = position[i] - position[poseLink.From];
			}
			array[i] = Quaternion.Inverse(rotation[i]) * BodyMath.BoneFrame(along) * unframe[i];
		}
		return array;
	}

	internal static string? Ratio(float modelRootHeight, float bodyRootHeight, out float ratio)
	{
		ratio = 1f;
		if (bodyRootHeight < 0.1f)
		{
			return "the root (hips) stands at " + bodyRootHeight.ToString("0.###") + " m on the body";
		}
		ratio = Math.Max(0f, modelRootHeight) / bodyRootHeight;
		return null;
	}

	internal static List<PoseReach> Reachable(IReadOnlyList<PoseReach> reaches, bool[] skip)
	{
		List<PoseReach> list = new List<PoseReach>(reaches.Count);
		foreach (PoseReach reach in reaches)
		{
			if (!skip[reach.Upper] && !skip[reach.Lower] && !skip[reach.End])
			{
				list.Add(reach);
			}
		}
		return list;
	}

	internal static float LimbScale(Vector3 modelUpper, Vector3 modelLower, Vector3 modelEnd, Vector3 bodyUpper, Vector3 bodyLower, Vector3 bodyEnd, float fallback)
	{
		float num = (bodyLower - bodyUpper).Length() + (bodyEnd - bodyLower).Length();
		float num2 = (modelLower - modelUpper).Length() + (modelEnd - modelLower).Length();
		if (!(num < 0.0001f) && !(num2 < 0.0001f))
		{
			return num2 / num;
		}
		return fallback;
	}

	internal static string? ValidateReach(IReadOnlyList<PoseReach> reaches, int count)
	{
		for (int i = 0; i < reaches.Count; i++)
		{
			PoseReach poseReach = reaches[i];
			if (poseReach.Upper < 0 || poseReach.Lower < 0 || poseReach.End < 0 || poseReach.Upper >= count || poseReach.Lower >= count || poseReach.End >= count)
			{
				return "reach " + i + " points outside the " + count + " links";
			}
			if (poseReach.Upper == poseReach.Lower || poseReach.Lower == poseReach.End || poseReach.Upper == poseReach.End)
			{
				return "reach " + i + " needs three different links";
			}
		}
		return null;
	}

	internal static Vector3 Elbow(Vector3 root, Vector3 target, float upper, float lower, Vector3 bend, out Vector3 end)
	{
		Vector3 vector = target - root;
		float num = vector.Length();
		Vector3 vector2 = ((num > 1E-05f) ? (vector / num) : Vector3.UnitY);
		float num2 = Math.Abs(upper - lower) + 0.0001f;
		float num3 = Math.Clamp(num, num2, Math.Max(num2, upper + lower - 0.0001f));
		end = root + vector2 * num3;
		Vector3 value = bend - vector2 * Vector3.Dot(bend, vector2);
		if (value.LengthSquared() < 1E-10f)
		{
			value = Vector3.Cross(vector2, (Math.Abs(vector2.Y) < 0.99f) ? Vector3.UnitY : Vector3.UnitX);
		}
		float num4 = (upper * upper + num3 * num3 - lower * lower) / (2f * num3);
		float num5 = MathF.Sqrt(Math.Max(0f, upper * upper - num4 * num4));
		return root + vector2 * num4 + Vector3.Normalize(value) * num5;
	}

	internal static Vector3 Root(Vector3 modelRootRest, Vector3 bodyRoot, Vector3 bodyRootRest, float ratio)
	{
		return modelRootRest + (bodyRoot - bodyRootRest) * ratio;
	}
}
