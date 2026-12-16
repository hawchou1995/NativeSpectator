using System.Collections.Generic;

namespace ForgeAudio;

internal sealed class PrewarmProgress
{
	internal const int MaxRefused = 600;

	private readonly string _identity;

	private readonly string[] _cues;

	private int _next;

	private int _refused;

	internal bool Done { get; private set; }

	internal string? Current
	{
		get
		{
			if (!Done)
			{
				return _cues[_next];
			}
			return null;
		}
	}

	internal PrewarmProgress(string identity, string[] cues)
	{
		_identity = identity;
		_cues = cues;
		Done = cues.Length == 0;
	}

	internal static string[] OneShots(IEnumerable<CueDefinition> cues)
	{
		List<string> list = new List<string>();
		foreach (CueDefinition cue in cues)
		{
			if (!cue.Loop)
			{
				list.Add(cue.Name);
			}
		}
		return list.ToArray();
	}

	internal string? Report(PrewarmStep step, string detail = "")
	{
		if (Done)
		{
			return null;
		}
		switch (step)
		{
		case PrewarmStep.Waiting:
			return null;
		case PrewarmStep.Refused:
			if (++_refused < 600)
			{
				return null;
			}
			Done = true;
			return _identity + " sounds could not be prewarmed: " + _cues[_next] + " was refused " + _refused + " times (" + detail + ").";
		default:
			_refused = 0;
			if (++_next >= _cues.Length)
			{
				Done = true;
			}
			return null;
		}
	}
}
