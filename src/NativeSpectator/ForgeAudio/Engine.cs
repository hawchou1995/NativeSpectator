using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ForgeCore;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeAudio;

internal static class Engine
{
	private static readonly Playback?[] Logical = new Playback[256];

	private static int _active;

	private static readonly NativeVoice?[] Voices = new NativeVoice[64];

	private static readonly bool[] Eligible = new bool[64];

	private static readonly VoiceRank?[] Ranks = new VoiceRank?[64];

	private static readonly OcclusionSchedule Occlusion = new OcclusionSchedule();

	private static readonly string StatesFull = "all " + 256 + " sound states are in use.";

	private static readonly string VoicesBusy = "all " + 64 + " voices are busy with sounds that may not be stolen.";

	private static readonly System.Random Random = new System.Random();

	private static readonly Queue<AudioHandle> EndNotifications = new Queue<AudioHandle>();

	private static bool _clearing;

	private static long _generation;

	private static bool _selfTested;

	private static readonly ConcurrentQueue<AudioLibrary> PendingDispose = new ConcurrentQueue<AudioLibrary>();

	private static readonly ConcurrentQueue<(AudioHandle Handle, float Value, ControlKind Kind)> PendingControl = new ConcurrentQueue<(AudioHandle, float, ControlKind)>();

	internal static volatile bool DeviceChanged;

	private static readonly PlayOptions DefaultOptions = new PlayOptions();

	private static readonly Playback?[] BusPlays = new Playback[256];

	private static readonly BusMember[] BusMembers = new BusMember[256];

	private static readonly int[] Victims = new int[256];

	private static readonly Playback?[] CategoryPlays = new Playback[256];

	private static readonly BusMember[] CategoryMembers = new BusMember[256];

	private static readonly DuckSource[] Duckers = new DuckSource[256];

	private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

	private const float JumpMetres = 10f;

	private const float TargetLostFade = 0.15f;

	private const float SpeedOfSound = 343f;

	internal static void QueueDispose(AudioLibrary library)
	{
		PendingDispose.Enqueue(library);
	}

	internal static PlayResult Play(AudioLibrary library, string cueName, EmitterKind kind, Vector3 position, Transform? target, PlayOptions? options)
	{
		PlayResult? playResult = Refuse(library, cueName);
		if (playResult.HasValue)
		{
			return playResult.GetValueOrDefault();
		}
		if (cueName == null || !library.Cues.TryGetValue(cueName, out CueHandle value))
		{
			return Missing(library, cueName);
		}
		return Play(value, kind, position, target, options);
	}

	internal static PlayResult? Refuse(AudioLibrary library, string? cueName)
	{
		if (!AudioKit.Ready)
		{
			return new PlayResult(PlayStatus.Failed, null, new AudioFailure(AudioError.NotReady, "ForgeAudio is not loaded."));
		}
		if (!AudioKit.OnMainThread)
		{
			AudioFailure error = new AudioFailure(AudioError.WrongThread, library.Identity + ": Play must run on the Unity main thread.");
			AudioLog.Report(error);
			return new PlayResult(PlayStatus.Failed, null, error);
		}
		if (library.IsDisposed)
		{
			return Fail(library, cueName, AudioError.LibraryDisposed, "library was disposed.");
		}
		AudioFailure? error2 = library.Error;
		if (error2.HasValue)
		{
			AudioFailure valueOrDefault = error2.GetValueOrDefault();
			return Fail(library, cueName, valueOrDefault.Code, valueOrDefault.Detail);
		}
		return null;
	}

	internal static PlayResult Missing(AudioLibrary library, string? cueName)
	{
		if (cueName != null && library.Catalog.Failures.TryGetValue(cueName, out var value))
		{
			return Fail(library, cueName, value.Code, value.Detail);
		}
		if (!library.IsLoaded)
		{
			return Fail(library, cueName, AudioError.NotReady, "still loading; play after library.IsLoaded.");
		}
		return Fail(library, cueName, AudioError.CueNotFound, "does not exist in " + ((library.Files != null) ? "its file list" : library.Folder) + " (cues: " + string.Join(", ", library.Cues.Keys.Take(12)) + ((library.Cues.Count > 12) ? ", ..." : "") + ").");
	}

	internal static PlayResult Play(CueHandle cue, EmitterKind kind, Vector3 position, Transform? target, PlayOptions? options)
	{
		if (options == null)
		{
			options = DefaultOptions;
		}
		PlayRequest request = Pick(cue, options);
		return Play(cue, kind, position, target, in request);
	}

	internal static PlayRequest Pick(CueHandle cue, PlayOptions options)
	{
		CueDefinition definition = cue.Definition;
		PlayRequest result = default(PlayRequest);
		result.Gain = options.Gain;
		result.StartSeconds = options.StartSeconds;
		result.IsSelf = options.IsSelf;
		result.Emitter = options.Emitter;
		result.Prewarm = options.Prewarm;
		result.Dimension = options.Dimension ?? (-1);
		result.FixedDimension = options.Dimension.HasValue;
		result.Variant = options.Variant ?? VariantPick.Next(cue.Variants, ref cue.LastVariant, Random);
		result.Pitch = options.Pitch ?? (definition.PitchMin + (float)Random.NextDouble() * (definition.PitchMax - definition.PitchMin));
		result.CueGain = GainPick.At(definition.GainMin, definition.Gain, Random.NextDouble());
		return result;
	}

	internal static PlayResult Play(CueHandle cue, EmitterKind kind, Vector3 position, Transform? target, in PlayRequest request)
	{
		AudioLibrary library = cue.Library;
		CueDefinition definition = cue.Definition;
		string name = definition.Name;
		PlayResult? playResult = Refuse(library, name);
		if (playResult.HasValue)
		{
			return playResult.GetValueOrDefault();
		}
		if (_clearing || GameContext.Reloading)
		{
			return Fail(library, name, AudioError.NotReady, "refused during a level or checkpoint transition.");
		}
		double now = AudioClock.Now;
		if (now < cue.NextAllowed)
		{
			return new PlayResult(PlayStatus.Throttled);
		}
		if (kind == EmitterKind.Attached && NativeObjects.Gone(target))
		{
			return TargetGone(library, name);
		}
		int variant = request.Variant;
		float pitch = request.Pitch;
		if (kind == EmitterKind.Attached)
		{
			position = target.position;
		}
		if (!Finite(request.Gain, 0f, 4f) || !Finite(pitch, 0.1f, 3f) || !Finite(request.StartSeconds, 0f, float.MaxValue) || !Finite(request.CueGain, 0f, 4f) || variant < 0 || variant >= cue.Variants || !Vec.Finite(position) || (request.FixedDimension && request.Dimension < 0))
		{
			return Fail(library, name, AudioError.InvalidOptions, "needs gain 0-4, pitch 0.1-3, StartSeconds >= 0, Variant below the variant count, a finite position and Dimension >= 0.");
		}
		if (!definition.Loop && !request.Prewarm && Recording.Watched)
		{
			Report(cue, kind, position, in request, 0L);
		}
		switch (request.IsSelf ? definition.SelfPlace : definition.OtherPlace)
		{
		case Place.TwoD:
			kind = EmitterKind.TwoD;
			target = null;
			break;
		case Place.World:
			if (kind == EmitterKind.Attached)
			{
				kind = EmitterKind.Positioned;
				target = null;
			}
			break;
		}
		bool flag = kind != EmitterKind.TwoD;
		if (!ListenerOutput.Present || (flag && !GameContext.HasListener))
		{
			return Fail(library, name, AudioError.ListenerUnavailable, flag ? "world sound skipped: no level camera with an audio listener is active (level loading, ending or reloading)." : "sound skipped: no active Unity audio listener yet.", PlayStatus.Failed, quiet: true);
		}
		int num = CueMix.ProfileAt(cue.Profiles, flag ? Vector3.Distance(GameContext.Ear, position) : 0f);
		ClipLease[] array = cue.Clips[num];
		if (array == null)
		{
			return new PlayResult(PlayStatus.DistanceCulled);
		}
		AudioClip clip = array[variant].Clip;
		if (clip == null || clip.WasCollected)
		{
			return Fail(library, name, AudioError.DecodeFailed, "lost its clip (destroyed by another mod).");
		}
		if (!definition.Loop && request.StartSeconds >= clip.length)
		{
			return Fail(library, name, AudioError.InvalidOptions, "StartSeconds is past the end of the clip.");
		}
		object obj = request.Emitter;
		if (obj == null)
		{
			obj = kind switch
			{
				EmitterKind.TwoD => Emitter.TwoDKey,
				EmitterKind.Attached => target.Pointer,
				_ => null,
			};
		}
		object obj2 = obj;
		int num2 = -1;
		int num3 = 0;
		int num4 = 0;
		Playback playback = null;
		for (int i = 0; i < Logical.Length; i++)
		{
			Playback playback2 = Logical[i];
			if (playback2 == null)
			{
				if (num2 < 0)
				{
					num2 = i;
				}
			}
			else if (!playback2.Prewarm && playback2.Cue == cue)
			{
				num3++;
				if (obj2 != null && obj2.Equals(playback2.Emitter.Key))
				{
					num4++;
					playback = playback2;
				}
			}
		}
		if (num2 < 0 || num3 >= definition.MaxVoices || num4 >= definition.MaxPerEmitter)
		{
			return Reject(cue, (num2 < 0) ? StatesFull : ((num3 >= definition.MaxVoices) ? ("maxVoices " + definition.MaxVoices + " reached.") : ("maxPerEmitter " + definition.MaxPerEmitter + " reached for emitter '" + obj2?.ToString() + "' (held by a play of the same cue " + (now - playback.Started).ToString("0.00", Inv) + " s old, " + playback.State.ToString() + ((playback.FadeEnd > 0.0) ? ", fading out" : "") + ").")), num2 >= 0);
		}
		int dimension = ((kind == EmitterKind.TwoD) ? (-1) : (request.FixedDimension ? request.Dimension : GameContext.DimensionAt(position)));
		Emitter emitter = new Emitter(kind, obj2, position, target, dimension, request.FixedDimension);
		AudioHandle audioHandle = new AudioHandle(++_generation);
		Playback playback3 = new Playback(audioHandle, cue, emitter, clip, flag, num2, request.Gain, pitch, request.StartSeconds % clip.length, now)
		{
			CueGain = request.CueGain,
			Prewarm = request.Prewarm
		};
		UpdatePosition(playback3);
		Measure(playback3);
		playback3.PlacedAt = playback3.Position;
		if (playback3.Attenuation <= 0f && !definition.Loop)
		{
			return new PlayResult(PlayStatus.DistanceCulled);
		}
		int num5 = 0;
		BusDefinition bus = cue.Bus;
		if (bus.Seats > 0)
		{
			int num6 = 0;
			for (int j = 0; j < Logical.Length; j++)
			{
				Playback playback4 = Logical[j];
				if (playback4 != null && !playback4.Prewarm && !(playback4.FadeEnd > 0.0) && playback4.Cue.Bus == bus && object.Equals(obj2, playback4.Emitter.Key))
				{
					BusPlays[num6] = playback4;
					BusMembers[num6++] = new BusMember(playback4.Cue.Definition.Priority, playback4.Audibility, playback4.Started);
				}
			}
			num5 = BusPolicy.Evict(BusMembers.AsSpan(0, num6), bus.Seats, definition.Priority, playback3.Audibility, Victims);
			if (num5 < 0)
			{
				return Reject(cue, "bus '" + bus.Name + "' holds stronger sounds in all " + bus.Seats + " seats for emitter '" + obj2?.ToString() + "'.", quiet: true);
			}
			if (num5 > 0 && request.Prewarm)
			{
				return Reject(cue, "a silent prewarm never replaces a sound on bus '" + bus.Name + "'.", quiet: true);
			}
		}
		AudioCategory category = bus.Category;
		int num7 = 0;
		for (int k = 0; k < Logical.Length; k++)
		{
			Playback playback5 = Logical[k];
			if (playback5 != null && !playback5.Prewarm && !(playback5.FadeEnd > 0.0) && playback5.Category == category && !Replacing(playback5, num5))
			{
				CategoryPlays[num7] = playback5;
				CategoryMembers[num7++] = new BusMember(playback5.Cue.Definition.Priority, playback5.Audibility, playback5.Started);
			}
		}
		int victim;
		CategoryAdmission categoryAdmission = CategoryPolicy.Admit(CategoryMembers.AsSpan(0, num7), AudioCategories.Limits[(int)category], definition.Priority, playback3.Audibility, out victim);
		switch (categoryAdmission)
		{
		case CategoryAdmission.Refuse:
			return Reject(cue, "category '" + AudioCategories.Name(category) + "' has all " + AudioCategories.Limits[(int)category] + " places held by stronger or nearer sounds of every mod.", quiet: true);
		case CategoryAdmission.PushOut:
			if (request.Prewarm)
			{
				return Reject(cue, "a silent prewarm never pushes out a sound of category '" + AudioCategories.Name(category) + "'.", quiet: true);
			}
			break;
		}
		int num8 = ((playback3.Audibility > 0f || !definition.Loop) ? FindVoice(playback3, now) : (-1));
		if (num8 < 0 && !definition.Loop)
		{
			return Reject(cue, VoicesBusy);
		}
		for (int l = 0; l < num5; l++)
		{
			FadeOut(BusPlays[Victims[l]], 0.06f, EndReason.Replaced);
		}
		if (categoryAdmission == CategoryAdmission.PushOut)
		{
			FadeOut(CategoryPlays[victim], 0.06f, EndReason.PushedOut);
		}
		Logical[num2] = playback3;
		_active++;
		audioHandle.Playback = playback3;
		if (!request.Prewarm)
		{
			cue.NextAllowed = now + (double)definition.MinInterval;
		}
		if (definition.Loop && Recording.Watched)
		{
			Report(cue, kind, position, in request, audioHandle.Generation);
		}
		try
		{
			if (num8 >= 0)
			{
				StartVoice(playback3, num8, now);
			}
			else
			{
				playback3.State = PlaybackState.Virtualized;
			}
			return new PlayResult((num8 >= 0) ? PlayStatus.Played : PlayStatus.Virtualized, audioHandle);
		}
		catch (Exception ex)
		{
			End(playback3, EndReason.Failed);
			return Fail(library, name, AudioError.VoiceFailed, "Unity refused to start the voice: " + ex);
		}
	}

	private static void Report(CueHandle cue, EmitterKind kind, Vector3 position, in PlayRequest request, long loop)
	{
		ShownSound sound = new ShownSound(cue.Seen, kind switch
		{
			EmitterKind.TwoD => ShownPlace.TwoD,
			EmitterKind.Attached => ShownPlace.Attached,
			_ => ShownPlace.World,
		}, position, request.Variant, request.Pitch, request.Gain, request.IsSelf, loop);
		Recording.Sound(in sound);
	}

	private static bool Replacing(Playback p, int evictions)
	{
		for (int i = 0; i < evictions; i++)
		{
			if (BusPlays[Victims[i]] == p)
			{
				return true;
			}
		}
		return false;
	}

	private static void FadeOut(Playback p, float seconds, EndReason reason)
	{
		if (!(p.FadeEnd > 0.0))
		{
			p.FadeStart = AudioClock.Now;
			p.FadeEnd = p.FadeStart + (double)seconds;
			p.State = PlaybackState.Fading;
			p.FadeReason = reason;
		}
	}

	private static PlayResult Fail(AudioLibrary library, string? cue, AudioError code, string detail, PlayStatus status = PlayStatus.Failed, bool quiet = false)
	{
		AudioFailure error = new AudioFailure(code, library.Identity + "/" + cue + ": " + detail);
		string key = library.Identity + "|" + cue + "|" + code;
		if (!quiet)
		{
			AudioLog.Report(key, error);
		}
		return new PlayResult(status, null, error);
	}

	internal static PlayResult TargetGone(AudioLibrary library, string? cue)
	{
		return Fail(library, cue, AudioError.TargetDestroyed, "cannot follow a destroyed object.", PlayStatus.Failed, quiet: true);
	}

	private static PlayResult Reject(CueHandle cue, string detail, bool quiet = false)
	{
		return Fail(cue.Library, cue.Definition.Name, AudioError.VoiceLimit, "rejected: " + detail, PlayStatus.BudgetRejected, quiet);
	}

	private static bool Finite(float n, float min, float max)
	{
		if (float.IsFinite(n) && n >= min)
		{
			return n <= max;
		}
		return false;
	}

	private static void Replace(Playback p)
	{
		p.Emitter.Dimension = GameContext.DimensionAt(p.Position);
		p.PlacedAt = p.Position;
	}

	private static void UpdatePosition(Playback p)
	{
		if (p.Emitter.Kind == EmitterKind.Attached)
		{
			if (!p.TargetLost)
			{
				p.Position = p.Emitter.Target.position;
			}
		}
		else
		{
			p.Position = p.Emitter.Position;
		}
	}

	private static void Measure(Playback p)
	{
		float num = 1f;
		if (p.Spatial)
		{
			num = ((GameContext.HasListener && p.Emitter.Dimension == GameContext.Dimension) ? p.Cue.Definition.Space.Attenuation(Vector3.Distance(GameContext.Ear, p.Position)) : 0f);
		}
		p.Attenuation = num;
		p.Audibility = num * p.Gain * p.CueGain * p.Cue.Bus.Gain;
	}

	private static string Name(Playback p)
	{
		return p.Cue.Library.Identity + "/" + p.Cue.Definition.Name;
	}

	private static int FindVoice(Playback incoming, double now)
	{
		for (int i = 0; i < Voices.Length; i++)
		{
			Ranks[i] = Voices[i]?.Owner?.Rank;
		}
		return VoicePolicy.Select(Ranks, incoming.Rank, now);
	}

	private static void StartVoice(Playback p, int slot, double now)
	{
		NativeVoice nativeVoice = Voices[slot];
		if (nativeVoice != null && !nativeVoice.Alive)
		{
			if (nativeVoice.Owner != null)
			{
				End(nativeVoice.Owner, EndReason.Failed);
			}
			if (nativeVoice.Root != null && !nativeVoice.Root.WasCollected)
			{
				UnityEngine.Object.Destroy(nativeVoice.Root);
			}
			nativeVoice = (Voices[slot] = null);
		}
		if (nativeVoice == null)
		{
			nativeVoice = (Voices[slot] = new NativeVoice("ForgeAudio.Voice." + slot));
		}
		Playback owner = nativeVoice.Owner;
		if (owner != null)
		{
			if (owner.Cue.Definition.Loop)
			{
				Virtualize(owner);
			}
			else
			{
				End(owner, EndReason.Stolen);
			}
		}
		nativeVoice.Reset();
		nativeVoice.Owner = p;
		p.RealSlot = slot;
		p.Started = now;
		p.State = ((p.FadeEnd > 0.0) ? PlaybackState.Fading : PlaybackState.Playing);
		Occlusion.Reset(slot);
		nativeVoice.Source.clip = p.Clip;
		nativeVoice.Source.loop = p.Cue.Definition.Loop;
		nativeVoice.Source.pitch = p.Pitch;
		nativeVoice.WrittenPitch = p.Pitch;
		nativeVoice.Source.time = (float)(p.Phase % (double)p.Clip.length);
		Apply(p, nativeVoice, 0f);
		nativeVoice.Source.Play();
		p.Progress = new OneShotProgress(p.Phase, AudioSettings.dspTime, now);
	}

	private static void Virtualize(Playback p)
	{
		if (p.RealSlot >= 0)
		{
			Voices[p.RealSlot].Reset();
		}
		p.RealSlot = -1;
		p.State = PlaybackState.Virtualized;
	}

	private static void SelfTest()
	{
		_selfTested = true;
		NativeVoice nativeVoice = null;
		AudioClip audioClip = null;
		try
		{
			audioClip = AudioClip.Create("ForgeAudio.SelfTest", 441, 1, 44100, stream: false);
			Il2CppStructArray<float> data = new Il2CppStructArray<float>(441L);
			if (!AudioClip.SetData(audioClip, data, 441, 0))
			{
				throw new InvalidOperationException("Unity refused the silent test clip.");
			}
			nativeVoice = new NativeVoice("ForgeAudio.SelfTest");
			nativeVoice.Probe(audioClip);
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.VoiceFailed, "Voice self-test failed: Unity could not create or start an AudioSource, so no sound can play: " + ex);
		}
		finally
		{
			if (nativeVoice != null && nativeVoice.Root != null && !nativeVoice.Root.WasCollected)
			{
				UnityEngine.Object.Destroy(nativeVoice.Root);
			}
			if (audioClip != null && !audioClip.WasCollected)
			{
				UnityEngine.Object.Destroy(audioClip);
			}
		}
	}

	private static void UpdateDoppler(Playback p, double now)
	{
		double num = now - p.LastDoppler;
		if (num < 0.02)
		{
			return;
		}
		if (p.HasPrev && GameContext.HasListener)
		{
			Vector3 vector = p.Position - GameContext.Ear;
			float magnitude = vector.magnitude;
			if (magnitude > 0.5f)
			{
				Vector3 rhs = vector / magnitude;
				float num2 = Vector3.Dot((p.Position - p.PrevPosition) / (float)num, rhs);
				float num3 = Vector3.Dot(GameContext.EarVelocity, rhs);
				float num4 = (343f + num3) / Math.Max(68.6f, 343f + num2);
				float num5 = Math.Clamp(1f + (num4 - 1f) * p.Cue.Definition.Space.Doppler, 0.5f, 2f);
				p.Doppler += (num5 - p.Doppler) * 0.3f;
			}
		}
		p.PrevPosition = p.Position;
		p.HasPrev = true;
		p.LastDoppler = now;
	}

	private static void UpdateDucking()
	{
		int num = 0;
		for (int i = 0; i < Logical.Length; i++)
		{
			Playback playback = Logical[i];
			if (playback != null && !(playback.FadeEnd > 0.0) && !(playback.Audibility <= 0f) && playback.Cue.Bus.DuckMask != 0)
			{
				Duckers[num++] = new DuckSource(i, playback.Cue.Bus.DuckMask, DuckPolicy.Factor(playback.Cue.Bus.DuckDb));
			}
		}
		Span<DuckSource> span = Duckers.AsSpan(0, num);
		for (int j = 0; j < Logical.Length; j++)
		{
			Playback playback2 = Logical[j];
			if (playback2 != null)
			{
				playback2.DuckTarget = ((num == 0) ? 1f : DuckPolicy.Target(span, j, playback2.Category));
			}
		}
	}

	internal static void Tick()
	{
		if (DeviceChanged)
		{
			DeviceChanged = false;
			RecoverDevice();
		}
		AudioLibrary result;
		while (PendingDispose.TryDequeue(out result))
		{
			result.Dispose();
		}
		(AudioHandle, float, ControlKind) result2;
		while (PendingControl.TryDequeue(out result2))
		{
			Control(result2.Item1, result2.Item2, result2.Item3);
		}
		if (!_selfTested && ListenerOutput.Present)
		{
			SelfTest();
		}
		double now = GameContext.Now;
		if (_active == 0)
		{
			DispatchEnded();
			return;
		}
		double dspTime = AudioSettings.dspTime;
		for (int i = 0; i < Logical.Length; i++)
		{
			Playback playback = Logical[i];
			if (playback == null)
			{
				continue;
			}
			if (playback.Emitter.Kind == EmitterKind.Attached && !playback.TargetLost && NativeObjects.Gone(playback.Emitter.Target))
			{
				playback.TargetLost = true;
				FadeOut(playback, 0.15f, EndReason.TargetDestroyed);
			}
			if (playback.Clip == null || playback.Clip.WasCollected)
			{
				AudioLog.Report("clip-destroyed", AudioError.DecodeFailed, "Clip destroyed: " + Name(playback));
				End(playback, EndReason.Failed);
				continue;
			}
			if (playback.FadeEnd > 0.0 && now >= playback.FadeEnd)
			{
				End(playback, playback.FadeReason);
				continue;
			}
			if (playback.RealSlot >= 0 && !Voices[playback.RealSlot].Alive)
			{
				AudioLog.Report("voice-destroyed", AudioError.NotReady, "Owned Unity voice was destroyed: " + Name(playback));
				End(playback, EndReason.Failed);
				continue;
			}
			if (playback.RealSlot >= 0)
			{
				AudioSource source = Voices[playback.RealSlot].Source;
				if (playback.Cue.Definition.Loop)
				{
					if (!source.isPlaying && now - playback.Started > 0.1)
					{
						Virtualize(playback);
					}
				}
				else
				{
					OneShotState oneShotState = playback.Progress.Update(source.time, source.isPlaying, playback.Clip.length, source.pitch, dspTime, now);
					if (oneShotState != 0)
					{
						if (oneShotState == OneShotState.Stalled)
						{
							AudioLog.Report("one-shot-stalled", AudioError.NotReady, "Unity one-shot position and DSP clock stalled; voice reclaimed: " + Name(playback));
						}
						End(playback, (oneShotState != OneShotState.Completed) ? EndReason.Failed : EndReason.Completed);
						continue;
					}
				}
			}
			playback.Phase += Math.Max(0.0, now - playback.LastTick) * (double)playback.Pitch;
			playback.LastTick = now;
			if (playback.Cue.Definition.Loop)
			{
				playback.Phase %= playback.Clip.length;
			}
			UpdatePosition(playback);
			if (playback.Emitter.Kind == EmitterKind.Attached && !playback.Emitter.FixedDimension && !playback.TargetLost && (playback.Position - playback.PlacedAt).sqrMagnitude > 100f)
			{
				Replace(playback);
			}
			if (playback.Spatial && playback.Cue.Definition.Space.Doppler > 0f)
			{
				UpdateDoppler(playback, now);
			}
			if (!Vec.Finite(playback.Position))
			{
				AudioLog.Report("emitter-non-finite", AudioError.InvalidOptions, "Emitter position became non-finite: " + Name(playback));
				End(playback, EndReason.Failed);
				continue;
			}
			Measure(playback);
			if (playback.RealSlot >= 0 && playback.Audibility <= 0f && playback.Cue.Definition.Loop)
			{
				Virtualize(playback);
			}
		}
		for (int j = 0; j < Logical.Length; j++)
		{
			Playback playback2 = Logical[j];
			if (playback2 != null && playback2.RealSlot < 0 && !(playback2.Audibility <= 0f))
			{
				int num = FindVoice(playback2, now);
				if (num >= 0)
				{
					StartVoice(playback2, num, now);
				}
			}
		}
		for (int k = 0; k < Voices.Length; k++)
		{
			Playback playback3 = Voices[k]?.Owner;
			Eligible[k] = playback3 != null && playback3.Spatial && playback3.Cue.Definition.Environment && playback3.Audibility > 0f && GameContext.HasListener;
		}
		int num2;
		while ((num2 = Occlusion.Next(Frame.Count, now, Eligible)) >= 0)
		{
			Playback owner = Voices[num2].Owner;
			owner.OcclusionTarget = (GameContext.Occluded(owner.Position, owner.Emitter.Target) ? 0.35f : 1f);
		}
		UpdateDucking();
		float dt = Math.Clamp(Frame.UnscaledDeltaTime, 0f, 0.1f);
		for (int l = 0; l < Voices.Length; l++)
		{
			NativeVoice nativeVoice = Voices[l];
			if (nativeVoice?.Owner != null)
			{
				Apply(nativeVoice.Owner, nativeVoice, dt);
			}
		}
		DispatchEnded();
	}

	private static void RecoverDevice()
	{
		for (int i = 0; i < Logical.Length; i++)
		{
			Playback playback = Logical[i];
			if (playback != null)
			{
				if (playback.Cue.Definition.Loop)
				{
					Virtualize(playback);
				}
				else
				{
					End(playback, EndReason.DeviceChanged);
				}
			}
		}
	}

	private static void Apply(Playback p, NativeVoice v, float dt)
	{
		float num = ((dt == 0f) ? 1f : (1f - MathF.Exp((0f - dt) * 12f)));
		p.Occlusion += (p.OcclusionTarget - p.Occlusion) * num;
		p.Duck = ((dt == 0f) ? p.DuckTarget : DuckPolicy.Step(p.Duck, p.DuckTarget, dt));
		float num2 = ((p.FadeEnd > 0.0) ? ((float)Math.Clamp((p.FadeEnd - GameContext.Now) / (p.FadeEnd - p.FadeStart), 0.0, 1.0)) : 1f);
		float num3 = Math.Clamp(p.Audibility * GameContext.Volume(p.Category) * p.Occlusion * p.Duck * num2, 0f, 1f);
		if (num3 != v.WrittenVolume)
		{
			v.Source.volume = num3;
			v.WrittenVolume = num3;
		}
		float num4 = Math.Clamp(p.Pitch * p.Doppler, 0.1f, 3f);
		if (num4 != v.WrittenPitch)
		{
			v.Source.pitch = num4;
			v.WrittenPitch = num4;
		}
		float num5 = 0f;
		if (p.Spatial && GameContext.HasListener)
		{
			Vector3 lhs = p.Position - GameContext.Ear;
			float magnitude = lhs.magnitude;
			SpaceDefinition space = p.Cue.Definition.Space;
			num5 = ((magnitude < 0.01f) ? 0f : (Math.Clamp(Vector3.Dot(lhs, GameContext.Right) / magnitude, -1f, 1f) * 0.75f * Math.Min(1f, magnitude / space.Near) * space.Blend * (1f - space.Spread / 180f)));
		}
		if (num5 != v.WrittenPan)
		{
			v.Source.panStereo = num5;
			v.WrittenPan = num5;
		}
	}

	internal static bool Control(AudioHandle handle, float value, ControlKind kind)
	{
		if (!AudioKit.Ready)
		{
			return false;
		}
		if (Environment.CurrentManagedThreadId != AudioKit.MainThread)
		{
			PendingControl.Enqueue((handle, value, kind));
			return true;
		}
		if (!Finite(value, 0f, (kind == ControlKind.Gain) ? 4 : 3600))
		{
			AudioLog.Report(AudioError.InvalidOptions, "AudioHandle." + kind.ToString() + ": " + value + " is out of range (gain 0-4, fade 0-3600 s).");
			return false;
		}
		Playback playback = handle.Playback;
		if (playback == null)
		{
			return false;
		}
		if (kind == ControlKind.Stop)
		{
			if (value == 0f)
			{
				End(playback, EndReason.Stopped);
			}
			else if (playback.FadeEnd <= 0.0)
			{
				playback.FadeStart = AudioClock.Now;
				playback.FadeEnd = playback.FadeStart + (double)value;
				playback.State = PlaybackState.Fading;
			}
		}
		else
		{
			playback.Gain = value;
		}
		return true;
	}

	private static void End(Playback p, EndReason reason)
	{
		if (!p.Handle.Gate.Ended)
		{
			if (p.RealSlot >= 0)
			{
				Voices[p.RealSlot].Reset();
			}
			p.RealSlot = -1;
			if (Logical[p.LogicalSlot] != null)
			{
				_active--;
			}
			Logical[p.LogicalSlot] = null;
			p.Handle.Finish(reason);
		}
	}

	internal static void StopLibrary(AudioLibrary library, float fadeSeconds)
	{
		for (int i = 0; i < Logical.Length; i++)
		{
			Playback playback = Logical[i];
			if (playback != null && playback.Cue.Library == library && !Control(playback.Handle, fadeSeconds, ControlKind.Stop))
			{
				break;
			}
		}
	}

	internal static void DisposeLibrary(AudioLibrary library)
	{
		for (int i = 0; i < Logical.Length; i++)
		{
			Playback playback = Logical[i];
			if (playback?.Cue.Library == library)
			{
				End(playback, EndReason.LibraryDisposed);
			}
		}
		Assets.ReleaseLibrary(library);
	}

	internal static void Clear(EndReason reason)
	{
		if (_clearing)
		{
			return;
		}
		_clearing = true;
		try
		{
			for (int i = 0; i < Logical.Length; i++)
			{
				Playback playback = Logical[i];
				if (playback != null)
				{
					End(playback, reason);
				}
			}
			for (int j = 0; j < Voices.Length; j++)
			{
				NativeVoice nativeVoice = Voices[j];
				if (nativeVoice != null && nativeVoice.Root != null)
				{
					UnityEngine.Object.Destroy(nativeVoice.Root);
				}
				Voices[j] = null;
				Eligible[j] = false;
				Occlusion.Reset(j);
			}
			DispatchEnded();
		}
		finally
		{
			_clearing = false;
		}
	}

	internal static void NotifyEnded(AudioHandle handle)
	{
		EndNotifications.Enqueue(handle);
	}

	private static void DispatchEnded()
	{
		int count = EndNotifications.Count;
		while (count-- > 0)
		{
			EndNotifications.Dequeue().DispatchEnded();
		}
	}
}
