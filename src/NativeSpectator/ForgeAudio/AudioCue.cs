using UnityEngine;

namespace ForgeAudio;

public sealed class AudioCue
{
	internal readonly ulong Key;

	private CueHandle? _cue;

	public AudioLibrary Library { get; }

	public string Name { get; }

	public bool IsReady
	{
		get
		{
			if (!Library.IsDisposed)
			{
				if (_cue == null)
				{
					return Library.Has(Name);
				}
				return true;
			}
			return false;
		}
	}

	internal AudioCue(AudioLibrary library, string name)
	{
		Library = library;
		Name = name;
		Key = SyncKey.Of(name);
	}

	public PlayResult Play(PlayOptions? options = null)
	{
		CueHandle cue;
		return Resolve(out cue) ?? Engine.Play(cue, EmitterKind.TwoD, default(Vector3), null, options);
	}

	public PlayResult Play(Vector3 position, PlayOptions? options = null)
	{
		CueHandle cue;
		return Resolve(out cue) ?? Engine.Play(cue, EmitterKind.Positioned, position, null, options);
	}

	public PlayResult Play(Transform follow, PlayOptions? options = null)
	{
		CueHandle cue;
		return Resolve(out cue) ?? Engine.Play(cue, EmitterKind.Attached, default(Vector3), follow, options);
	}

	public PlayResult PlayEverywhere(Vector3 position, PlayOptions? options = null, bool reliable = false)
	{
		CueHandle cue;
		return Resolve(out cue) ?? SyncPlays.Play(this, cue, SyncPlace.World, position, options, reliable);
	}

	public PlayResult PlayEverywhere(PlayOptions? options = null, bool reliable = false)
	{
		CueHandle cue;
		return Resolve(out cue) ?? SyncPlays.Play(this, cue, SyncPlace.TwoD, default(Vector3), options, reliable);
	}

	internal PlayResult? Resolve(out CueHandle cue)
	{
		cue = null;
		PlayResult? playResult = Engine.Refuse(Library, Name);
		if (playResult.HasValue)
		{
			return playResult.GetValueOrDefault();
		}
		if (_cue == null)
		{
			if (!Library.Cues.TryGetValue(Name, out CueHandle value))
			{
				return Engine.Missing(Library, Name);
			}
			_cue = value;
		}
		cue = _cue;
		return null;
	}
}
