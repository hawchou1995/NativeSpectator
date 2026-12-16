using System;

namespace ForgeCore;

internal static class RosterSearch
{
	internal static int IndexOf<TState>(int count, TState state, Func<TState, int, ulong> lookupAt, ulong wanted)
	{
		if (wanted == 0L)
		{
			return -1;
		}
		for (int i = 0; i < count; i++)
		{
			if (lookupAt(state, i) == wanted)
			{
				return i;
			}
		}
		return -1;
	}
}
