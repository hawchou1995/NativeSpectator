using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal static class Pacing
{
	internal const uint IdleLeastMs = 10000u;

	internal const uint LeadMs = 2000u;

	internal const float Fast = 8f;

	internal static List<IdleSpan> IdleSpans(IReadOnlyList<bool> busy, uint durationMs)
	{
		List<IdleSpan> list = new List<IdleSpan>();
		int num = (int)((durationMs + 999) / 1000);
		int num2 = -1;
		for (int i = 0; i <= num; i++)
		{
			if (i < num && (i >= busy.Count || !busy[i]))
			{
				if (num2 < 0)
				{
					num2 = i;
				}
			}
			else if (num2 >= 0)
			{
				uint num3 = (uint)(num2 * 1000);
				uint num4 = Math.Min(durationMs, (uint)(i * 1000));
				if (num4 - num3 >= 10000 && num4 - 2000 > num3)
				{
					list.Add(new IdleSpan(num3, num4 - 2000));
				}
				num2 = -1;
			}
		}
		return list;
	}

	internal static bool Idle(List<IdleSpan> spans, uint nowMs)
	{
		foreach (IdleSpan span in spans)
		{
			if (nowMs >= span.FromMs && nowMs < span.ToMs)
			{
				return true;
			}
		}
		return false;
	}
}
