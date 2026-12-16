using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal sealed record ModDifference(IReadOnlyList<string> OnlyHere, IReadOnlyList<string> OnlyRecorded, IReadOnlyList<(string Guid, string Recorded, string Here)> OtherVersion)
{
	internal static ModDifference Of(IReadOnlyList<PluginEntry> recorded, IReadOnlyList<PluginEntry> here)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (PluginEntry item in here)
		{
			dictionary[item.Guid] = item.Version;
		}
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (PluginEntry item2 in recorded)
		{
			dictionary2[item2.Guid] = item2.Version;
		}
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<(string, string, string)> list3 = new List<(string, string, string)>();
		foreach (var (text3, text4) in dictionary2)
		{
			if (!dictionary.TryGetValue(text3, out var value))
			{
				list2.Add(text3);
			}
			else if (value != text4)
			{
				list3.Add((text3, text4, value));
			}
		}
		foreach (string key in dictionary.Keys)
		{
			if (!dictionary2.ContainsKey(key))
			{
				list.Add(key);
			}
		}
		list.Sort(StringComparer.OrdinalIgnoreCase);
		list2.Sort(StringComparer.OrdinalIgnoreCase);
		list3.Sort(((string, string, string) a, (string, string, string) b) => StringComparer.OrdinalIgnoreCase.Compare(a.Item1, b.Item1));
		return new ModDifference(list, list2, list3);
	}
}
