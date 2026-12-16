using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeAudio;

internal static class SyncPlays
{
	private static NetEvent<SyncedPlay>? _lossy;

	private static NetEvent<SyncedPlay>? _reliable;

	private static readonly Dictionary<ulong, AudioLibrary> Libraries = new Dictionary<ulong, AudioLibrary>();

	private static readonly PlayOptions Default = new PlayOptions();

	internal static void Open()
	{
		try
		{
			NetChannel netChannel = Net.Open("NAinfini.ForgeAudio");
			_lossy = netChannel.Event<SyncedPlay>("play", Receive, NetDelivery.Lossy);
			_reliable = netChannel.Event<SyncedPlay>("play-reliable", Receive);
		}
		catch (Exception ex)
		{
			_lossy = (_reliable = null);
			Plugin.Error("Plays for every player are off: the kit's network channel could not open: " + ex);
		}
	}

	internal static void Register(AudioLibrary library)
	{
		if (Libraries.TryGetValue(library.Key, out AudioLibrary value))
		{
			AudioLog.Report(AudioError.DuplicateLibrary, library.Identity + " and " + value.Identity + " have the same network name; " + library.Identity + "'s plays are not played for other players.");
		}
		else
		{
			Libraries[library.Key] = library;
		}
	}

	internal static void Forget(AudioLibrary library)
	{
		if (Libraries.TryGetValue(library.Key, out AudioLibrary value) && value == library)
		{
			Libraries.Remove(library.Key);
		}
	}

	internal static PlayResult Play(AudioCue reference, CueHandle cue, SyncPlace place, Vector3 position, PlayOptions? options, bool reliable)
	{
		if (cue.Definition.Loop)
		{
			AudioFailure error = new AudioFailure(AudioError.InvalidOptions, cue.Library.Identity + "/" + cue.Definition.Name + ": a loop is not played for every player (a player who joins later would miss it); start it on each player.");
			AudioLog.Report(cue.Library.Identity + "|" + cue.Definition.Name + "|everywhere-loop", error);
			return new PlayResult(PlayStatus.Failed, null, error);
		}
		PlayRequest request = Engine.Pick(cue, options ?? Default);
		bool flag = place == SyncPlace.World;
		if (flag && !request.FixedDimension)
		{
			request.Dimension = GameContext.DimensionAt(position);
			request.FixedDimension = true;
		}
		PlayResult result = Engine.Play(cue, flag ? EmitterKind.Positioned : EmitterKind.TwoD, position, null, in request);
		bool flag2 = result.Status == PlayStatus.Throttled;
		if (!flag2)
		{
			bool flag3 = result.Status == PlayStatus.Failed;
			if (flag3)
			{
				AudioError code = result.Error.Code;
				bool flag4 = (((uint)(code - 9) <= 1u || (uint)(code - 12) <= 1u) ? true : false);
				flag3 = flag4;
			}
			flag2 = flag3;
		}
		if (flag2)
		{
			return result;
		}
		Send(SyncCodec.Encode(reference.Library.Key, reference.Key, place, position.x, position.y, position.z, request.Gain, request.CueGain, request.Pitch, request.StartSeconds, request.Dimension, request.Variant), reliable, cue);
		return result;
	}

	private static void Send(SyncedPlay message, bool reliable, CueHandle cue)
	{
		try
		{
			(reliable ? _reliable : _lossy)?.Broadcast(message);
		}
		catch (Exception ex)
		{
			AudioLog.Report("everywhere-send", new AudioFailure(AudioError.VoiceFailed, cue.Library.Identity + "/" + cue.Definition.Name + ": the play could not be sent to the other players: " + ex));
		}
	}

	private static void Receive(ulong sender, SyncedPlay message)
	{
		if (!AudioKit.Ready)
		{
			return;
		}
		AudioLibrary value;
		if (!SyncCodec.TryDecode(in message, out SyncRequest request, out string reason))
		{
			Net.Drop("audio-play-unreadable");
			AudioLog.Report("everywhere-bad|" + sender, new AudioFailure(AudioError.InvalidOptions, "A play from player " + sender + " was dropped: " + reason + "."));
		}
		else if (!Libraries.TryGetValue(request.Library, out value) || value.IsDisposed)
		{
			AudioLog.Report("everywhere-no-library|" + request.Library, new AudioFailure(AudioError.CueNotFound, "A play from player " + sender + " names a sound library (network id " + request.Library.ToString("x") + ") this player does not have; the two copies of the mod differ."));
		}
		else if (value.IsLoaded)
		{
			if (!value.CueKeys.TryGetValue(request.Cue, out CueHandle value2))
			{
				AudioLog.Report("everywhere-no-cue|" + value.Identity + "|" + request.Cue, new AudioFailure(AudioError.CueNotFound, value.Identity + ": a play from player " + sender + " names a cue (network id " + request.Cue.ToString("x") + ") this player's library does not have or could not load; the two copies of the mod differ."));
			}
			else if (value2.Definition.Loop || request.Variant >= value2.Variants)
			{
				Net.Drop("audio-play-mismatch");
				AudioLog.Report("everywhere-shape|" + value.Identity + "|" + value2.Definition.Name, new AudioFailure(AudioError.InvalidOptions, value.Identity + "/" + value2.Definition.Name + ": a play from player " + sender + " does not fit this player's cue (a loop, or variant " + request.Variant + " of " + value2.Variants + "); the two copies of the mod differ."));
			}
			else
			{
				PlayRequest playRequest = default(PlayRequest);
				playRequest.Gain = request.Gain;
				playRequest.CueGain = request.CueGain;
				playRequest.Pitch = request.Pitch;
				playRequest.StartSeconds = request.StartSeconds;
				playRequest.Variant = request.Variant;
				playRequest.IsSelf = false;
				playRequest.Dimension = request.Dimension;
				playRequest.FixedDimension = request.Place == SyncPlace.World;
				PlayRequest request2 = playRequest;
				bool flag = request.Place == SyncPlace.World;
				Engine.Play(value2, flag ? EmitterKind.Positioned : EmitterKind.TwoD, flag ? new Vector3(request.X, request.Y, request.Z) : default(Vector3), null, in request2);
			}
		}
	}
}
