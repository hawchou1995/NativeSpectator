using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class Series
{
	internal readonly List<uint> Times = new List<uint>();

	internal readonly List<short> Values = new List<short>();

	internal uint MinGapMs = 1000u;

	internal void Add(uint ms, int value)
	{
		if (Times.Count > 0)
		{
			List<uint> times = Times;
			if (ms - times[times.Count - 1] < MinGapMs)
			{
				List<short> values = Values;
				values[values.Count - 1] = (short)value;
				return;
			}
		}
		Times.Add(ms);
		Values.Add((short)value);
	}

	internal int At(uint ms)
	{
		int result = -1;
		for (int i = 0; i < Times.Count && Times[i] <= ms; i++)
		{
			result = Values[i];
		}
		return result;
	}
}
