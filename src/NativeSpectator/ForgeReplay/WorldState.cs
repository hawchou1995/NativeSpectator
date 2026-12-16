using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class WorldState
{
	internal const int MaxEntities = 4096;

	internal readonly Pose[] Poses = new Pose[4096];

	internal readonly Dictionary<int, (ulong DataId, ulong Dimension, float FullHealth)> Enemies = new Dictionary<int, (ulong, ulong, float)>();

	internal readonly Dictionary<StateKey, byte[]> Objects = new Dictionary<StateKey, byte[]>();

	internal readonly Dictionary<StateKey, byte[]> Extras = new Dictionary<StateKey, byte[]>();

	internal readonly byte[]?[] PlayerStatus = new byte[4][];

	internal readonly PlayerKit[] PlayerKits = new PlayerKit[4];

	internal readonly float[] PlayerForward = new float[4];

	internal readonly float[] PlayerRight = new float[4];

	internal readonly float[] PlayerCrouch = new float[4];

	internal readonly float[] PlayerAimPitch = new float[4];

	internal const float MotionStep = 0.05f;

	internal readonly byte[] EnemyLocomotion = new byte[4096];

	internal readonly ulong[] LimbsGone = new ulong[4096];

	internal const int MaxLimbId = 63;

	internal readonly List<ItemSpawned> ItemSpawns = new List<ItemSpawned>();

	internal const float SmoothSeconds = 0.06f;

	internal const float SnapMeters = 2f;

	private const uint SmoothGapMs = 250u;

	private readonly float[] ShownX = new float[4096];

	private readonly float[] ShownY = new float[4096];

	private readonly float[] ShownZ = new float[4096];

	private readonly float[] ShownVx = new float[4096];

	private readonly float[] ShownVy = new float[4096];

	private readonly float[] ShownVz = new float[4096];

	private readonly uint[] ShownAt = new uint[4096];

	private readonly bool[] ShownOn = new bool[4096];

	internal void Clear()
	{
		Array.Clear(ShownOn);
		Array.Clear(Poses);
		Enemies.Clear();
		Objects.Clear();
		Extras.Clear();
		Array.Clear(PlayerStatus);
		Array.Clear(PlayerKits);
		Array.Clear(PlayerForward);
		Array.Clear(PlayerRight);
		Array.Clear(PlayerCrouch);
		Array.Clear(PlayerAimPitch);
		Array.Clear(EnemyLocomotion);
		Array.Clear(LimbsGone);
		ItemSpawns.Clear();
	}

	internal static ulong LimbBit(ulong limb)
	{
		if (limb > 63)
		{
			return 0uL;
		}
		return (ulong)(1L << (int)limb);
	}

	internal bool Place(int entity, uint timeMs, out float x, out float y, out float z, out float qx, out float qy, out float qz, out float qw)
	{
		ref Pose reference = ref Poses[entity];
		if (!reference.Present)
		{
			x = (y = (z = (qx = (qy = (qz = (qw = 0f))))));
			return false;
		}
		if (!reference.HasNext || timeMs <= reference.TimeMs)
		{
			x = reference.X;
			y = reference.Y;
			z = reference.Z;
			qx = reference.Qx;
			qy = reference.Qy;
			qz = reference.Qz;
			qw = reference.Qw;
			return true;
		}
		float num = MathF.Min(1f, (float)(timeMs - reference.TimeMs) / (float)(reference.NextMs - reference.TimeMs));
		x = reference.X + (reference.NextX - reference.X) * num;
		y = reference.Y + (reference.NextY - reference.Y) * num;
		z = reference.Z + (reference.NextZ - reference.Z) * num;
		float num2 = ((reference.Qx * reference.NextQx + reference.Qy * reference.NextQy + reference.Qz * reference.NextQz + reference.Qw * reference.NextQw < 0f) ? (-1f) : 1f);
		qx = reference.Qx + (reference.NextQx * num2 - reference.Qx) * num;
		qy = reference.Qy + (reference.NextQy * num2 - reference.Qy) * num;
		qz = reference.Qz + (reference.NextQz * num2 - reference.Qz) * num;
		qw = reference.Qw + (reference.NextQw * num2 - reference.Qw) * num;
		float num3 = MathF.Sqrt(qx * qx + qy * qy + qz * qz + qw * qw);
		if (num3 > 1E-06f)
		{
			qx /= num3;
			qy /= num3;
			qz /= num3;
			qw /= num3;
		}
		return true;
	}

	internal bool Shown(int entity, uint timeMs, out float x, out float y, out float z, out float qx, out float qy, out float qz, out float qw)
	{
		if (!Place(entity, timeMs, out x, out y, out z, out qx, out qy, out qz, out qw))
		{
			ShownOn[entity] = false;
			return false;
		}
		float num = x - ShownX[entity];
		float num2 = y - ShownY[entity];
		float num3 = z - ShownZ[entity];
		if (!ShownOn[entity] || timeMs < ShownAt[entity] || timeMs - ShownAt[entity] > 250 || num * num + num2 * num2 + num3 * num3 > 4f)
		{
			ShownOn[entity] = true;
			ShownAt[entity] = timeMs;
			ShownX[entity] = x;
			ShownY[entity] = y;
			ShownZ[entity] = z;
			ShownVx[entity] = (ShownVy[entity] = (ShownVz[entity] = 0f));
			return true;
		}
		float num4 = (float)(timeMs - ShownAt[entity]) / 1000f;
		if (num4 > 0f)
		{
			ShownAt[entity] = timeMs;
			ShownX[entity] = Ease(ShownX[entity], x, ref ShownVx[entity], num4);
			ShownY[entity] = Ease(ShownY[entity], y, ref ShownVy[entity], num4);
			ShownZ[entity] = Ease(ShownZ[entity], z, ref ShownVz[entity], num4);
		}
		x = ShownX[entity];
		y = ShownY[entity];
		z = ShownZ[entity];
		return true;
	}

	private static float Ease(float current, float target, ref float velocity, float dt)
	{
		float num = 33.333336f;
		float num2 = num * dt;
		float num3 = 1f / (1f + num2 + 0.48f * num2 * num2 + 0.235f * num2 * num2 * num2);
		float num4 = current - target;
		float num5 = (velocity + num * num4) * dt;
		velocity = (velocity - num * num5) * num3;
		return target + (num4 + num5) * num3;
	}
}
