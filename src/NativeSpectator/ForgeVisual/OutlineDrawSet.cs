using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal static class OutlineDrawSet
{
	public static int Collect<T>(IEnumerable<T> candidates, Func<T, bool> drawn, Func<T, int> draws, int budget, List<T> into)
	{
		into.Clear();
		int num = 0;
		int num2 = 0;
		foreach (T candidate in candidates)
		{
			if (!drawn(candidate))
			{
				num++;
				continue;
			}
			int num3 = draws(candidate);
			if (num2 + num3 <= budget)
			{
				num2 += num3;
				into.Add(candidate);
			}
		}
		return num;
	}
}
