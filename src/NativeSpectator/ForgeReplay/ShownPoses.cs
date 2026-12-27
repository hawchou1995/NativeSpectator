using System;
using System.Collections.Generic;
using Enemies;
using HawReplayVisual;
using UnityEngine;

namespace ForgeReplay;

internal static class ShownPoses
{
	private sealed class Playing
	{
		internal JointTrack Track;

		internal long StartMs;
	}

	private static readonly Dictionary<PoseTrackId, Playing> Tracks = new Dictionary<PoseTrackId, Playing>();

	private static readonly Dictionary<IntPtr, JointPlayer?> Players = new Dictionary<IntPtr, JointPlayer>();

	private static readonly Dictionary<int, JointClip?> Clips = new Dictionary<int, JointClip>();

	private static readonly List<PoseTrackId> Done = new List<PoseTrackId>();

	private static WorldState? _restore;

	private static readonly Dictionary<PoseTrackId, ShownPoseRecord> Waiting = new Dictionary<PoseTrackId, ShownPoseRecord>();

	private static readonly List<PoseTrackId> Retrying = new List<PoseTrackId>();

	private static WorldState? _state;

	internal static void Present(PayloadReader r, WorldState state, uint timeMs)
	{
		ShownPoseRecord p = ShownCodec.ReadPose(r);
		if (p.Stopped)
		{
			Stop(p.Key, p.StopFade);
		}
		else
		{
			Begin(in p, state, timeMs);
		}
	}

	internal static void Frame(uint positionMs)
	{
		if (_restore != null)
		{
			WorldState restore = _restore;
			_restore = null;
			foreach (var (stateKey2, bytes) in restore.Extras)
			{
				if (stateKey2.Kind == 98)
				{
					ShownPoseRecord p = ShownCodec.ReadPose(new PayloadReader(bytes));
					Begin(in p, restore, positionMs);
				}
			}
		}
		if (Waiting.Count > 0)
		{
			Retry(positionMs);
		}
		if (Tracks.Count == 0)
		{
			return;
		}
		foreach (var (item, playing2) in Tracks)
		{
			if (!playing2.Track.Seek((float)(positionMs - playing2.StartMs) / 1000f))
			{
				Done.Add(item);
			}
		}
		foreach (PoseTrackId item2 in Done)
		{
			Tracks.Remove(item2);
		}
		Done.Clear();
	}

	internal static void Jumped(WorldState state)
	{
		StopAll();
		_restore = state;
	}

	internal static void Reset()
	{
		StopAll();
		_restore = null;
		Players.Clear();
		Clips.Clear();
		_state = null;
	}

	private static void Retry(uint nowMs)
	{
		Retrying.AddRange(Waiting.Keys);
		foreach (PoseTrackId item in Retrying)
		{
			ShownPoseRecord p = Waiting[item];
			Waiting.Remove(item);
			if (_state == null || !_state.Extras.ContainsKey(item.State))
			{
				if (p.Anchor == 1)
				{
					Skipped.Note("a clip's puppet was never there while it played", "pose " + item);
				}
			}
			else
			{
				Begin(in p, _state, nowMs);
			}
		}
		Retrying.Clear();
	}

	private static void StopAll()
	{
		Waiting.Clear();
		foreach (Playing value in Tracks.Values)
		{
			value.Track.Stop();
		}
		Tracks.Clear();
	}

	private static void Stop(PoseTrackId key, float fade)
	{
		Waiting.Remove(key);
		if (Tracks.Remove(key, out Playing value))
		{
			value.Track.Stop(fade);
		}
	}

	private static void Begin(in ShownPoseRecord p, WorldState state, uint nowMs)
	{
		PoseTrackId key = p.Key;
		Stop(key, 0f);
		_state = state;
		string text = ShownPlayback.Name(state, p.Name);
		if (text == null)
		{
			return;
		}
		float num = (float)(nowMs - p.StartMs) / 1000f;
		Animator animator;
		JointPlayer jointPlayer = Body(p.Anchor, p.Id, out animator);
		if (jointPlayer == null)
		{
			Waiting[key] = p;
			return;
		}
		JointClip jointClip = Clip(p.Name, text, jointPlayer, animator);
		if (jointClip == null || (!p.Loop && num >= jointClip.Duration))
		{
			return;
		}
		JointMask jointMask = new JointMask();
		int num2 = 0;
		for (int i = 0; i < 50; i++)
		{
			if ((p.Joints & (ulong)(1L << i)) != 0L)
			{
				jointMask.AddJoints(new int[1] { i }, (p.Weights == null) ? 1f : ((float)(int)p.Weights[num2++] / 100f));
			}
		}
		try
		{
			JointPlayback playback = new JointPlayback(Time.time - Math.Max(0f, num), p.Loop, jointMask, Math.Clamp(p.Weight, 0f, 1f), p.FadeIn, p.FadeOut);
			JointTrack track = jointPlayer.Play(jointClip, in playback);
			Tracks[key] = new Playing
			{
				Track = track,
				StartMs = p.StartMs
			};
		}
		catch (Exception ex) when (((ex is InvalidOperationException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			Skipped.Note("a clip could not be played on its puppet", text + ": " + ex.Message);
		}
	}

	private static JointPlayer? Body(byte anchor, int id, out Animator? animator)
	{
		animator = null;
		if (anchor == 1)
		{
			Animator copy = Puppeteer.StandInOf(id)?.Animator;
			if ((object)copy == null || copy.WasCollected)
			{
				return null;
			}
			animator = copy;
			string refusal2;
			return Bound(copy.Pointer, () => Models.BindJoints(copy, "player copy " + id, out refusal2));
		}
		EnemyAgent enemy = Puppeteer.EnemyAgent(id);
		if (enemy == null || enemy.WasCollected)
		{
			return null;
		}
		animator = enemy.Anim;
		string refusal;
		return Bound(enemy.Pointer, () => Models.BindJoints(enemy, out refusal));
	}

	private static JointPlayer? Bound(IntPtr body, Func<JointPlayer?> bind)
	{
		if (Players.TryGetValue(body, out JointPlayer value) && (value == null || (value.Root != null && !value.Root.WasCollected)))
		{
			return value;
		}
		JointPlayer jointPlayer = bind();
		if (jointPlayer == null)
		{
			Skipped.Note("a puppet's body cannot take a joint clip", "body " + body);
		}
		return Players[body] = jointPlayer;
	}

	private static JointClip? Clip(int id, string name, JointPlayer player, Animator? animator)
	{
		if (Clips.TryGetValue(id, out JointClip value) && value != null)
		{
			return value;
		}
		JointClip jointClip = JointClip.Find(name);
		if (jointClip == null && name.StartsWith("game/", StringComparison.Ordinal) && animator != null)
		{
			jointClip = player.CaptureGameClip(name.Substring(5), animator, null, out string refusal);
			if (jointClip == null)
			{
				Skipped.Note("a game clip the puppet cannot play", name + ": " + refusal);
			}
		}
		else if (jointClip == null)
		{
			Skipped.Note("a clip this install does not have (its mod is not installed)", name);
		}
		return Clips[id] = jointClip;
	}
}
