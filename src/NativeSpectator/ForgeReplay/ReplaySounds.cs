using System.Collections.Generic;
using HawReplayAudio;
using UnityEngine;

namespace ForgeReplay;

internal static class ReplaySounds
{
	private const int PruneAt = 64;

	private static readonly List<GameSoundHandle> Playing = new List<GameSoundHandle>();

	internal static List<(float Time, uint Id, bool Own)>? Trace;

	internal static bool Post(string name, Vector3 at)
	{
		if (!AudioKit.TryGameEventId(name.Trim(), out var id))
		{
			return false;
		}
		Trace?.Add((Time.realtimeSinceStartup, id, true));
		GameSoundHandle gameSoundHandle = AudioKit.PlayGameEvent(id, at);
		if (gameSoundHandle == null)
		{
			return false;
		}
		if (Playing.Count >= 64)
		{
			Playing.RemoveAll((GameSoundHandle played) => !played.IsPlaying);
		}
		Playing.Add(gameSoundHandle);
		return true;
	}

	internal static void StopAll()
	{
		foreach (GameSoundHandle item in Playing)
		{
			item.Stop();
		}
		Playing.Clear();
	}
}
