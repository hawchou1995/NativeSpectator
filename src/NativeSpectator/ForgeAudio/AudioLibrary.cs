using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ForgeCore;
using UnityEngine;

namespace ForgeAudio;

public sealed class AudioLibrary : IDisposable
{
	internal Catalog Catalog = new Catalog();

	internal readonly Dictionary<string, CueHandle> Cues = new Dictionary<string, CueHandle>(StringComparer.OrdinalIgnoreCase);

	internal readonly List<ClipLease> Assets = new List<ClipLease>();

	internal readonly ulong Key;

	internal readonly Dictionary<ulong, CueHandle> CueKeys = new Dictionary<ulong, CueHandle>();

	internal Dictionary<string, string>? Files;

	internal Dictionary<string, byte[]>? Bytes;

	private static readonly PlayOptions Silent = new PlayOptions
	{
		Gain = 0f,
		Prewarm = true
	};

	private PrewarmProgress? _prewarm;

	public string Identity { get; }

	public string Folder { get; }

	public bool IsLoaded { get; internal set; }

	public bool IsDisposed { get; private set; }

	public AudioFailure? Error { get; internal set; }

	internal AudioLibrary(string identity, string folder)
	{
		Identity = identity;
		Folder = folder;
		Key = SyncKey.Of(identity);
	}

	internal string PathOf(string file)
	{
		if (Files == null)
		{
			return Path.Combine(Folder, file);
		}
		return Files[file];
	}

	public AudioCue Cue(string cue)
	{
		return new AudioCue(this, cue ?? throw new ArgumentNullException("cue"));
	}

	public static AudioLibrary? Find(string identity)
	{
		return ForgeAudio.Assets.Find(identity);
	}

	public bool Has(string cue)
	{
		if (cue != null)
		{
			return Cues.ContainsKey(cue);
		}
		return false;
	}

	public PlayResult Play(string cue, PlayOptions? options = null)
	{
		return Engine.Play(this, cue, EmitterKind.TwoD, default(Vector3), null, options);
	}

	public PlayResult Play(string cue, Vector3 position, PlayOptions? options = null)
	{
		return Engine.Play(this, cue, EmitterKind.Positioned, position, null, options);
	}

	public PlayResult Play(string cue, Transform follow, PlayOptions? options = null)
	{
		return Engine.Play(this, cue, EmitterKind.Attached, default(Vector3), follow, options);
	}

	public void StopAll(float fadeSeconds = 0f)
	{
		Engine.StopLibrary(this, fadeSeconds);
	}

	public void Dispose()
	{
		if (!IsDisposed)
		{
			if (!AudioKit.Ready)
			{
				IsDisposed = true;
				return;
			}
			if (Environment.CurrentManagedThreadId != AudioKit.MainThread)
			{
				Engine.QueueDispose(this);
				return;
			}
			IsDisposed = true;
			Engine.DisposeLibrary(this);
		}
	}

	public AudioSustain Sustain(string cue, Transform owner, PlayOptions? options = null, Func<bool>? keepWhile = null)
	{
		if (owner == null)
		{
			throw new ArgumentNullException("owner");
		}
		AudioSustain audioSustain = new AudioSustain(this, cue, owner, options, keepWhile);
		if (NativeObjects.Gone(owner) || IsDisposed)
		{
			audioSustain.IsActive = false;
			return audioSustain;
		}
		audioSustain.Voice = Play(cue, owner, options).Handle;
		Sustains.Add(audioSustain);
		return audioSustain;
	}

	public AudioVoice Voice(Transform anchor)
	{
		return new AudioVoice(this, anchor ?? throw new ArgumentNullException("anchor"));
	}

	public void Require(params string[] cues)
	{
		AudioFailure? error = Error;
		if (error.HasValue)
		{
			AudioFailure valueOrDefault = error.GetValueOrDefault();
			throw new InvalidDataException(Identity + " sounds cannot load: " + valueOrDefault);
		}
		if (!IsLoaded)
		{
			throw new InvalidOperationException(Identity + " sounds have not finished loading.");
		}
		string text = CueRequirement.Missing(Has, cues);
		if (text != null)
		{
			throw new InvalidDataException(Identity + " sounds missing from the audio folder or its cues.forge: " + text);
		}
	}

	public bool Prewarm()
	{
		if (IsDisposed || Error.HasValue)
		{
			return true;
		}
		if (!IsLoaded)
		{
			return false;
		}
		if (_prewarm == null)
		{
			_prewarm = new PrewarmProgress(Identity, PrewarmProgress.OneShots(Cues.Values.Select((CueHandle cue) => cue.Definition)));
		}
		string current = _prewarm.Current;
		if (current == null)
		{
			return true;
		}
		PlayResult playResult = Play(current, GameContext.Ear, Silent);
		PrewarmStep step = ((!playResult.Accepted && playResult.Status != PlayStatus.Throttled) ? ((playResult.Status == PlayStatus.Failed && playResult.Error.Code == AudioError.ListenerUnavailable) ? PrewarmStep.Waiting : PrewarmStep.Refused) : PrewarmStep.Started);
		string text = _prewarm.Report(step, playResult.Error.Detail ?? playResult.Status.ToString());
		if (text != null)
		{
			AudioLog.Report(AudioError.NotReady, text);
		}
		return _prewarm.Done;
	}

	internal void ResetPrewarm()
	{
		_prewarm = null;
	}

	public PlayResult Play(string cue, GameObject follow, PlayOptions? options = null)
	{
		if (!NativeObjects.Gone(follow))
		{
			return Play(cue, follow.transform, options);
		}
		return Engine.TargetGone(this, cue);
	}

	public AudioSustain Sustain(string cue, GameObject owner, PlayOptions? options = null, Func<bool>? keepWhile = null)
	{
		if (!NativeObjects.Gone(owner))
		{
			return Sustain(cue, owner.transform, options, keepWhile);
		}
		return new AudioSustain(this, cue, null, options, keepWhile)
		{
			IsActive = false
		};
	}
}
