using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeReplay;

internal sealed record ContentDifference(IReadOnlyList<string> Missing, IReadOnlyList<string> Changed)
{
	internal bool Any => Missing.Count + Changed.Count > 0;

	internal static ContentDifference Of(IReadOnlyList<ContentEntry> recorded, IReadOnlyList<ContentEntry> here)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (ContentEntry item in here)
		{
			dictionary[item.Package] = item.Hash;
		}
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		foreach (ContentEntry item2 in recorded)
		{
			if (!dictionary.TryGetValue(item2.Package, out var value))
			{
				list.Add(item2.Package);
			}
			else if (value != item2.Hash)
			{
				list2.Add(item2.Package);
			}
		}
		list.Sort(StringComparer.OrdinalIgnoreCase);
		list2.Sort(StringComparer.OrdinalIgnoreCase);
		return new ContentDifference(list, list2);
	}

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Missing = ");
		builder.Append(Missing);
		builder.Append(", Changed = ");
		builder.Append(Changed);
		return true;
	}
}
