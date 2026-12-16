using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal static class Highlights
{
	internal const uint LeadMs = 5000u;

	internal const uint StreakGapMs = 3000u;

	internal const uint BackGraceMs = 2000u;

	internal const int StreakLeast = 3;

	internal const int Most = 20;

	internal const float LowHealth = 0.25f;

	internal static uint Before(uint timeMs, uint notBefore = 0u)
	{
		return Math.Max(notBefore, (timeMs > 5000) ? (timeMs - 5000) : 0u);
	}

	internal static List<Highlight> Pick(Analysis analysis, Func<ulong, bool>? boss)
	{
		List<Highlight> found = new List<Highlight>();
		(uint First, uint Last, int Count)[] streaks = new(uint, uint, int)[4];
		foreach (KillLine kill in analysis.Kills)
		{
			int num = kill.Killer & 3;
			ref(uint, uint, int) reference = ref streaks[num];
			if (reference.Item3 > 0 && kill.TimeMs - reference.Item2 <= 3000)
			{
				reference.Item3++;
				reference.Item2 = kill.TimeMs;
			}
			else
			{
				Flush(num);
				streaks[num] = (First: kill.TimeMs, Last: kill.TimeMs, Count: 1);
			}
			if (boss != null && boss(kill.EnemyDataId))
			{
				found.Add(new Highlight(kill.TimeMs, HighlightKind.BossKill, num, 1, 10f, kill.Entity, kill.EnemyDataId, kill.SpawnMs));
			}
		}
		for (int i = 0; i < 4; i++)
		{
			Flush(i);
		}
		foreach (RescueLine rescue in analysis.Rescues)
		{
			if (rescue.Reviver >= 0 && rescue.Health <= 0.25f)
			{
				found.Add(new Highlight(rescue.TimeMs, HighlightKind.Rescue, rescue.Reviver, rescue.Revived, 8f, -1, 0uL));
			}
		}
		foreach (uint wipe in analysis.Wipes)
		{
			found.Add(new Highlight(wipe, HighlightKind.Wipe, -1, 0, 12f, -1, 0uL));
		}
		for (int j = 0; j < found.Count; j++)
		{
			Highlight highlight = found[j];
			float num2 = highlight.Score;
			foreach (Marker marker in analysis.Markers)
			{
				if (marker.TimeMs + 4000 >= highlight.TimeMs && marker.TimeMs <= highlight.TimeMs + 1000)
				{
					num2 += Director.Weight(marker.Kind);
				}
			}
			found[j] = highlight with
			{
				Score = num2
			};
		}
		found.Sort((Highlight a, Highlight b) => b.Score.CompareTo(a.Score));
		if (found.Count > 20)
		{
			found.RemoveRange(20, found.Count - 20);
		}
		found.Sort((Highlight a, Highlight b) => a.TimeMs.CompareTo(b.TimeMs));
		return found;
		void Flush(int slot)
		{
			(uint, uint, int) tuple = streaks[slot];
			if (tuple.Item3 >= 3)
			{
				found.Add(new Highlight(tuple.Item1, HighlightKind.MultiKill, slot, tuple.Item3, 3f * (float)tuple.Item3, -1, 0uL));
			}
			streaks[slot] = default((uint, uint, int));
		}
	}

	internal static long MarkLanding(Analysis analysis, uint nowMs, bool next, long lastLanding)
	{
		uint num = (uint)((!next && lastLanding >= 0 && nowMs >= lastLanding && nowMs < lastLanding + 2000) ? lastLanding : nowMs);
		long num2 = -1L;
		foreach (Marker marker in analysis.Markers)
		{
			uint num3 = Before(marker.TimeMs);
			bool num4;
			if (!next)
			{
				if (num3 >= num)
				{
					continue;
				}
				num4 = num3 > num2;
			}
			else
			{
				if (num3 <= num + 100)
				{
					continue;
				}
				if (num2 < 0)
				{
					goto IL_0075;
				}
				num4 = num3 < num2;
			}
			if (!num4)
			{
				continue;
			}
			goto IL_0075;
			IL_0075:
			num2 = num3;
		}
		return num2;
	}

	internal static int DownAt(Analysis analysis, uint timeMs)
	{
		foreach (Marker marker in analysis.Markers)
		{
			if (marker.Kind == MarkerKind.Down && marker.TimeMs == timeMs)
			{
				return marker.Slot;
			}
		}
		return -1;
	}
}
