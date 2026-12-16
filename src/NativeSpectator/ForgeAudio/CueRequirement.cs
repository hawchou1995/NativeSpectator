using System;
using System.Collections.Generic;

namespace ForgeAudio;

internal static class CueRequirement
{
	internal static string? Missing(Func<string, bool> has, IEnumerable<string> cues)
	{
		List<string> list = null;
		foreach (string cue in cues)
		{
			if (!has(cue))
			{
				(list ?? (list = new List<string>())).Add(cue);
			}
		}
		if (list != null)
		{
			return string.Join(", ", list);
		}
		return null;
	}
}
