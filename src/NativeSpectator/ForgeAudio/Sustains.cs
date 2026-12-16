using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeAudio;

internal static class Sustains
{
	private const float DefaultFade = 0.15f;

	private const double Interval = 0.25;

	private static readonly List<AudioSustain> All = new List<AudioSustain>();

	private static double _next;

	internal static void Add(AudioSustain sustain)
	{
		All.Add(sustain);
	}

	internal static void End(AudioSustain sustain, float fadeSeconds)
	{
		if (sustain.IsActive)
		{
			sustain.IsActive = false;
			sustain.Voice?.Stop(fadeSeconds);
			sustain.Voice = null;
			All.Remove(sustain);
		}
	}

	internal static void Tick()
	{
		if (All.Count == 0 || !GameContext.InLevel || GameContext.Reloading || GameContext.Now < _next)
		{
			return;
		}
		_next = GameContext.Now + 0.25;
		for (int num = All.Count - 1; num >= 0; num--)
		{
			AudioSustain audioSustain = All[num];
			if (audioSustain.Library.IsDisposed || Gone(audioSustain))
			{
				End(audioSustain, 0.15f);
			}
			else if (audioSustain.Voice == null || audioSustain.Voice.State == PlaybackState.Ended)
			{
				audioSustain.Voice = audioSustain.Library.Play(audioSustain.Cue, audioSustain.Owner, audioSustain.Options).Handle;
			}
		}
	}

	private static bool Gone(AudioSustain sustain)
	{
		Transform owner = sustain.Owner;
		if (NativeObjects.Gone(owner) || !owner.gameObject.activeInHierarchy)
		{
			return true;
		}
		if (sustain.KeepWhile == null)
		{
			return false;
		}
		try
		{
			return !sustain.KeepWhile();
		}
		catch (Exception ex)
		{
			AudioLog.Report(AudioError.CallbackFailed, sustain.Library.Identity + ": the keep-while check of '" + sustain.Cue + "' threw and ended it: " + ex);
			return true;
		}
	}

	internal static void Clear()
	{
		All.Clear();
	}
}
