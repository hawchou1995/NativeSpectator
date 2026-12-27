using System;
using System.Collections.Generic;
using HawReplayAudio;
using UnityEngine;

namespace ForgeReplay;

internal static class GameVoices
{
	private static readonly Dictionary<uint, int> LastFrame = new Dictionary<uint, int>();

	private static IDisposable? _watch;

	private static List<uint>? _caught;

	internal static void Begin()
	{
		End();
		_watch = AudioKit.ObserveGameEvents(Count);
		if (_watch == null)
		{
			Plugin.Logger.Error("The game's own sound posts cannot be watched, so a voice may play twice.");
		}
	}

	internal static void End()
	{
		_watch?.Dispose();
		_watch = null;
		LastFrame.Clear();
	}

	internal static bool PostedWithin(uint id, int frames)
	{
		if (LastFrame.TryGetValue(id, out var value))
		{
			return Time.frameCount - value <= frames;
		}
		return false;
	}

	internal static void Catch(List<uint>? into)
	{
		_caught = into;
	}

	private static void Count(uint id)
	{
		LastFrame[id] = Time.frameCount;
		ReplaySounds.Trace?.Add((Time.realtimeSinceStartup, id, false));
		_caught?.Add(id);
	}
}
