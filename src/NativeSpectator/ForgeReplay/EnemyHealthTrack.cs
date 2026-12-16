using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class EnemyHealthTrack
{
	private sealed class Run
	{
		internal uint SpawnMs;

		internal readonly List<(uint TimeMs, float After)> Readings = new List<(uint, float)>();
	}

	private readonly Dictionary<int, List<Run>> _runs = new Dictionary<int, List<Run>>();

	internal void Spawned(int entity, uint timeMs)
	{
		if (!_runs.TryGetValue(entity, out List<Run> value))
		{
			value = (_runs[entity] = new List<Run>());
		}
		value.Add(new Run
		{
			SpawnMs = timeMs
		});
	}

	internal void Add(int entity, uint timeMs, float after)
	{
		if (!_runs.TryGetValue(entity, out List<Run> value) || value.Count == 0)
		{
			return;
		}
		List<Run> list = value;
		List<(uint, float)> readings = list[list.Count - 1].Readings;
		if (readings.Count != 0)
		{
			if (readings[readings.Count - 1].Item1 > timeMs)
			{
				return;
			}
		}
		readings.Add((timeMs, after));
	}

	internal bool At(int entity, uint timeMs, out float remaining)
	{
		remaining = 0f;
		if (!_runs.TryGetValue(entity, out List<Run> value))
		{
			return false;
		}
		Run run = null;
		foreach (Run item in value)
		{
			if (item.SpawnMs <= timeMs)
			{
				run = item;
				continue;
			}
			break;
		}
		if (run == null || run.Readings.Count == 0)
		{
			return false;
		}
		int num = 0;
		int num2 = run.Readings.Count - 1;
		int num3 = -1;
		while (num <= num2)
		{
			int num4 = (num + num2) / 2;
			if (run.Readings[num4].TimeMs <= timeMs)
			{
				num3 = num4;
				num = num4 + 1;
			}
			else
			{
				num2 = num4 - 1;
			}
		}
		if (num3 < 0)
		{
			return false;
		}
		remaining = run.Readings[num3].After;
		return true;
	}
}
