using System;
using System.Collections.Generic;
using HawReplayFoundation;

namespace ForgeReplay;

internal static class EnemyPick
{
	internal const float Reach = 40f;

	internal const float AimDegrees = 6f;

	internal const float AimReach = 80f;

	internal const float BodyUp = 1f;

	internal static void Ranked(WorldState state, float x, float y, float z, Func<ulong, bool>? big, List<int> into)
	{
		into.Clear();
		List<(int, int, float)> list = new List<(int, int, float)>();
		foreach (KeyValuePair<int, (ulong, ulong, float)> enemy in state.Enemies)
		{
			enemy.Deconstruct(out var key, out var value);
			int num = key;
			(ulong, ulong, float) tuple = value;
			ref Pose reference = ref state.Poses[num];
			if (reference.Present)
			{
				float num2 = reference.X - x;
				float num3 = reference.Y - y;
				float num4 = reference.Z - z;
				float num5 = num2 * num2 + num3 * num3 + num4 * num4;
				if (!(num5 > 1600f))
				{
					bool flag = EnemyAlerts.Settle((EnemyAlert)(reference.State & 3u), state.EnemyLocomotion[num]) == EnemyAlert.Hunting;
					list.Add((num, ((!flag) ? 2 : 0) + ((!(big?.Invoke(tuple.Item1) ?? false)) ? 1 : 0), num5));
				}
			}
		}
		list.Sort(((int Entity, int Rank, float Squared) a, (int Entity, int Rank, float Squared) b) => (a.Rank == b.Rank) ? a.Squared.CompareTo(b.Squared) : a.Rank.CompareTo(b.Rank));
		foreach (var item in list)
		{
			into.Add(item.Item1);
		}
	}

	internal static int Next(List<int> ranked, int current)
	{
		if (ranked.Count != 0)
		{
			return ranked[(ranked.IndexOf(current) + 1) % ranked.Count];
		}
		return -1;
	}

	internal static int Aimed(WorldState state, float x, float y, float z, float fx, float fy, float fz)
	{
		int result = -1;
		float num = MathF.Cos((float)Math.PI / 30f);
		foreach (KeyValuePair<int, (ulong, ulong, float)> enemy in state.Enemies)
		{
			enemy.Deconstruct(out var key, out var _);
			int num2 = key;
			ref Pose reference = ref state.Poses[num2];
			if (!reference.Present)
			{
				continue;
			}
			float num3 = reference.X - x;
			float num4 = reference.Y + 1f - y;
			float num5 = reference.Z - z;
			float num6 = MathF.Sqrt(num3 * num3 + num4 * num4 + num5 * num5);
			if (!(num6 < 0.1f) && !(num6 > 80f))
			{
				float num7 = (num3 * fx + num4 * fy + num5 * fz) / num6;
				if (num7 > num)
				{
					num = num7;
					result = num2;
				}
			}
		}
		return result;
	}
}
