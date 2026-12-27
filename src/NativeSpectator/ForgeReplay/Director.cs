using System;
using System.Collections.Generic;
using HawReplayFoundation;

namespace ForgeReplay;

internal static class Director
{
	internal const uint WindowBeforeMs = 4000u;

	internal const uint WindowAfterMs = 1000u;

	internal const uint MinStayMs = 12000u;

	internal const float NearEnemy = 15f;

	internal const float SwitchMargin = 1.3f;

	internal const float BigEnemy = 7f;

	internal static float Weight(MarkerKind kind)
	{
		return kind switch
		{
			MarkerKind.Down => 8f,
			MarkerKind.Revive => 6f,
			MarkerKind.Alarm => 5f,
			MarkerKind.Scan => 4f,
			MarkerKind.Reactor => 4f,
			MarkerKind.Kill => 3f,
			MarkerKind.Terminal => 2f,
			MarkerKind.Door => 1f,
			MarkerKind.Chat => 1f,
			_ => 0f,
		};
	}

	internal static int Choose(WorldState state, Analysis analysis, uint timeMs, int current, uint lastSwitchMs, Func<ulong, bool>? big = null)
	{
		Span<float> span = stackalloc float[4];
		for (int i = 0; i < 4; i++)
		{
			if (!state.Poses[i].Present)
			{
				span[i] = -1f;
				continue;
			}
			span[i] = 1f;
			ref Pose reference = ref state.Poses[i];
			for (int j = 4; j < 4096; j++)
			{
				ref Pose reference2 = ref state.Poses[j];
				if (reference2.Present && EnemyAlerts.Settle((EnemyAlert)(reference2.State & 3u), state.EnemyLocomotion[j]) == EnemyAlert.Hunting)
				{
					float num = reference2.X - reference.X;
					float num2 = reference2.Y - reference.Y;
					float num3 = reference2.Z - reference.Z;
					if (num * num + num2 * num2 + num3 * num3 <= 225f)
					{
						span[i] += 0.5f;
					}
				}
			}
		}
		foreach (Marker marker in analysis.Markers)
		{
			int num4 = ((marker.Slot >= 0) ? marker.Slot : marker.Near);
			if (num4 >= 0 && marker.TimeMs + 4000 >= timeMs && marker.TimeMs <= timeMs + 1000 && !(span[num4] < 0f))
			{
				span[num4] += Weight(marker.Kind);
			}
		}
		int num5 = -1;
		float num6 = -1f;
		for (int k = 0; k < 4; k++)
		{
			if (span[k] >= 0f && (num5 < 0 || span[k] > num6))
			{
				num5 = k;
				num6 = span[k];
			}
		}
		if (big != null)
		{
			foreach (KeyValuePair<int, (ulong, ulong, float)> enemy in state.Enemies)
			{
				enemy.Deconstruct(out var key, out var _);
				int num7 = key;
				float num8 = EnemyScore(state, num7, big);
				if (num8 > num6)
				{
					num5 = num7;
					num6 = num8;
				}
			}
		}
		float num9 = ((current >= 0 && current < 4) ? span[current] : ((current >= 4) ? EnemyScore(state, current, big) : (-1f)));
		if (current < 0 || num9 < 0f)
		{
			return num5;
		}
		if (num5 == current || timeMs - lastSwitchMs < 12000)
		{
			return current;
		}
		if (!(num6 > num9 * 1.3f))
		{
			return current;
		}
		return num5;
	}

	private static float EnemyScore(WorldState state, int entity, Func<ulong, bool>? big)
	{
		bool flag = big == null;
		if (!flag)
		{
			bool flag2 = ((entity < 4 || entity >= 4096) ? true : false);
			flag = flag2;
		}
		if (flag || !state.Enemies.TryGetValue(entity, out (ulong, ulong, float) value) || !big(value.Item1))
		{
			return -1f;
		}
		ref Pose reference = ref state.Poses[entity];
		if (!reference.Present || EnemyAlerts.Settle((EnemyAlert)(reference.State & 3u), state.EnemyLocomotion[entity]) != EnemyAlert.Hunting)
		{
			return -1f;
		}
		for (int i = 0; i < 4; i++)
		{
			ref Pose reference2 = ref state.Poses[i];
			if (reference2.Present)
			{
				float num = reference2.X - reference.X;
				float num2 = reference2.Y - reference.Y;
				float num3 = reference2.Z - reference.Z;
				if (num * num + num2 * num2 + num3 * num3 <= 225f)
				{
					return 7f;
				}
			}
		}
		return -1f;
	}
}
