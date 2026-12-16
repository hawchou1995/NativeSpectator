using System;
using System.Collections.Generic;

namespace ForgeUI;

internal static class TeammateTags
{
	internal static readonly List<TeammateTagSource> All = new List<TeammateTagSource>();

	internal static int OverheadCount { get; private set; }

	internal static TeammateTagSource? Add(TeammateTagSource source)
	{
		for (int i = 0; i < All.Count; i++)
		{
			if (string.Equals(All[i].Id, source.Id, StringComparison.Ordinal))
			{
				Plugin.Error("ui-teammate-tag-not-added-name-already", source.Id + ": teammate tag not added: the name is already taken.");
				return null;
			}
		}
		All.Add(source);
		if (source.Place == TeammateTagPlace.Overhead)
		{
			OverheadCount++;
			PatchGroups.Ensure(PatchGroup.Markers);
		}
		return source;
	}

	internal static void Remove(TeammateTagSource source)
	{
		if (All.Remove(source) && source.Place == TeammateTagPlace.Overhead && --OverheadCount == 0)
		{
			TeammateOverheads.Clear();
		}
	}
}
