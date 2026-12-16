using System;
using System.Collections.Generic;
using System.Linq;

namespace ForgeReplay;

internal static class Skipped
{
	private static readonly Dictionary<string, (string Reason, string Example)> Pending = new Dictionary<string, (string, string)>(StringComparer.Ordinal);

	private static readonly Dictionary<string, int> Reasons = new Dictionary<string, int>(StringComparer.Ordinal);

	internal static int Count => Pending.Count;

	internal static void Note(string reason, string example)
	{
		string key = reason + "\n" + example;
		if (Pending.TryAdd(key, (reason, example)))
		{
			Reasons.TryGetValue(reason, out var value);
			Reasons[reason] = value + 1;
			if (value == 0)
			{
				Plugin.Logger.Error("Replay skipped what it could not restore: " + reason + " (first: " + example + ").");
			}
		}
	}

	internal static void Resolve(string reason, string example)
	{
		if (Pending.Remove(reason + "\n" + example) && Reasons.TryGetValue(reason, out var value))
		{
			if (value <= 1)
			{
				Reasons.Remove(reason);
			}
			else
			{
				Reasons[reason] = value - 1;
			}
		}
	}

	internal static void End()
	{
		if (Reasons.Count > 0)
		{
			Plugin.Logger.Error("The replay skipped " + Pending.Count + " things it could not restore: " + string.Join("; ", Reasons.Select<KeyValuePair<string, int>, string>((KeyValuePair<string, int> r) => r.Key + " x" + r.Value)) + ".");
		}
		Pending.Clear();
		Reasons.Clear();
	}
}
