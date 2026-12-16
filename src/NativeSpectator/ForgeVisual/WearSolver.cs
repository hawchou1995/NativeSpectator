using System;
using System.Collections.Generic;
using System.Numerics;

namespace ForgeVisual;

internal static class WearSolver
{
	internal static int[] Children(int[] parents)
	{
		int[] array = new int[parents.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = -1;
		}
		for (int j = 0; j < parents.Length; j++)
		{
			int num = parents[j];
			if (num >= 0)
			{
				array[num] = ((array[num] == -1) ? j : (-2));
			}
		}
		for (int k = 0; k < array.Length; k++)
		{
			if (array[k] == -2)
			{
				array[k] = -1;
			}
		}
		return array;
	}

	internal static string? Solve(IReadOnlyList<WearBone> bones, int[] parents, RestPose[] model, RestPose?[] game, out Quaternion[] offset, out float[] scale)
	{
		int count = bones.Count;
		offset = new Quaternion[count];
		scale = new float[count];
		for (int i = 0; i < count; i++)
		{
			offset[i] = Quaternion.Identity;
			scale[i] = 1f;
		}
		int num = IndexOf(bones, BodyBone.LeftUpperArm);
		int num2 = IndexOf(bones, BodyBone.RightUpperArm);
		int num3 = IndexOf(bones, BodyBone.Hips);
		if (num < 0 || num2 < 0 || num3 < 0 || !game[num].HasValue || !game[num2].HasValue || !game[num3].HasValue)
		{
			return "the bones must list LeftUpperArm, RightUpperArm and Hips, each on the game's body, to match the skeletons";
		}
		Quaternion value = BodyMath.SkeletonFrame(model[num].Position, model[num2].Position, model[num3].Position);
		Quaternion quaternion = BodyMath.SkeletonFrame(game[num].Value.Position, game[num2].Value.Position, game[num3].Value.Position) * Quaternion.Inverse(value);
		float span = (game[num2].Value.Position - game[num].Value.Position).Length() / Math.Max(0.0001f, (model[num2].Position - model[num].Position).Length());
		int[] array = Children(parents);
		for (int j = 0; j < count; j++)
		{
			RestPose? restPose = game[j];
			if (!restPose.HasValue)
			{
				continue;
			}
			RestPose valueOrDefault = restPose.GetValueOrDefault();
			if (!bones[j].Worn)
			{
				continue;
			}
			scale[j] = Measure(bones, model, game, bones[j].Scale, span);
			Vector3 v = Vector3.Zero;
			Vector3 to = Vector3.Zero;
			if (array[j] >= 0)
			{
				restPose = game[array[j]];
				if (restPose.HasValue)
				{
					RestPose valueOrDefault2 = restPose.GetValueOrDefault();
					v = model[array[j]].Position - model[j].Position;
					to = valueOrDefault2.Position - valueOrDefault.Position;
					goto IL_02b4;
				}
			}
			if (parents[j] >= 0)
			{
				restPose = game[parents[j]];
				if (restPose.HasValue)
				{
					RestPose valueOrDefault3 = restPose.GetValueOrDefault();
					v = model[j].Position - model[parents[j]].Position;
					to = valueOrDefault.Position - valueOrDefault3.Position;
				}
			}
			goto IL_02b4;
			IL_02b4:
			Quaternion quaternion2 = quaternion * model[j].Rotation;
			if (v.LengthSquared() > 1E-08f && to.LengthSquared() > 1E-08f)
			{
				quaternion2 = BodyMath.FromTo(BodyMath.Rotate(quaternion, v), to) * quaternion2;
			}
			offset[j] = Quaternion.Inverse(valueOrDefault.Rotation) * quaternion2;
		}
		return null;
	}

	internal static float Measure(IReadOnlyList<WearBone> bones, RestPose[] model, RestPose?[] game, BodyMeasure measure, float span)
	{
		return measure switch
		{
			BodyMeasure.LeftLeg => Chain(bones, model, game, span, BodyBone.LeftUpperLeg, BodyBone.LeftLowerLeg, BodyBone.LeftFoot),
			BodyMeasure.RightLeg => Chain(bones, model, game, span, BodyBone.RightUpperLeg, BodyBone.RightLowerLeg, BodyBone.RightFoot),
			BodyMeasure.LeftArm => Chain(bones, model, game, span, BodyBone.LeftUpperArm, BodyBone.LeftLowerArm, BodyBone.LeftHand),
			BodyMeasure.RightArm => Chain(bones, model, game, span, BodyBone.RightUpperArm, BodyBone.RightLowerArm, BodyBone.RightHand),
			_ => span,
		};
	}

	private static float Chain(IReadOnlyList<WearBone> bones, RestPose[] model, RestPose?[] game, float fallback, BodyBone a, BodyBone b, BodyBone c)
	{
		int num = IndexOf(bones, a);
		int num2 = IndexOf(bones, b);
		int num3 = IndexOf(bones, c);
		if (num >= 0 && num2 >= 0 && num3 >= 0)
		{
			RestPose? restPose = game[num];
			if (restPose.HasValue)
			{
				RestPose valueOrDefault = restPose.GetValueOrDefault();
				restPose = game[num2];
				if (restPose.HasValue)
				{
					RestPose valueOrDefault2 = restPose.GetValueOrDefault();
					restPose = game[num3];
					if (restPose.HasValue)
					{
						RestPose valueOrDefault3 = restPose.GetValueOrDefault();
						float num4 = (model[num2].Position - model[num].Position).Length() + (model[num3].Position - model[num2].Position).Length();
						float num5 = (valueOrDefault2.Position - valueOrDefault.Position).Length() + (valueOrDefault3.Position - valueOrDefault2.Position).Length();
						if (!(num4 > 0.0001f))
						{
							return fallback;
						}
						return num5 / num4;
					}
				}
			}
		}
		return fallback;
	}

	internal static float LocalScale(float scale, float bodyScale, float modelRestScale, float gameBoneScale)
	{
		return scale * bodyScale * modelRestScale / ((Math.Abs(gameBoneScale) > 1E-06f) ? gameBoneScale : 1f);
	}

	internal static int IndexOf(IReadOnlyList<WearBone> bones, BodyBone body)
	{
		for (int i = 0; i < bones.Count; i++)
		{
			if (bones[i].Body == body)
			{
				return i;
			}
		}
		return -1;
	}
}
