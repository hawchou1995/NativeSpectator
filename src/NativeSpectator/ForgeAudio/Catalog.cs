using System;
using System.Collections.Generic;
using System.Linq;

namespace ForgeAudio;

internal sealed class Catalog
{
	internal readonly Dictionary<string, CueDefinition> Cues = new Dictionary<string, CueDefinition>(StringComparer.OrdinalIgnoreCase);

	internal readonly Dictionary<string, BusDefinition> Buses = new Dictionary<string, BusDefinition>(StringComparer.OrdinalIgnoreCase);

	internal readonly Dictionary<string, AudioFailure> Failures = new Dictionary<string, AudioFailure>(StringComparer.OrdinalIgnoreCase);

	internal AudioFailure? Error;

	internal string[] Files => Cues.Values.SelectMany((CueDefinition cue) => cue.Clips).Distinct<string>(StringComparer.OrdinalIgnoreCase).OrderBy<string, string>((string file) => file, StringComparer.OrdinalIgnoreCase)
		.ToArray();

	internal HashSet<string> DirectFiles => new HashSet<string>(Cues.Values.Where((CueDefinition cue) => cue.IsDirect).SelectMany((CueDefinition cue) => cue.Clips), StringComparer.OrdinalIgnoreCase);

	internal HashSet<string> MixedFiles => new HashSet<string>(Cues.Values.Where((CueDefinition cue) => !cue.IsDirect).SelectMany((CueDefinition cue) => cue.Clips), StringComparer.OrdinalIgnoreCase);
}
