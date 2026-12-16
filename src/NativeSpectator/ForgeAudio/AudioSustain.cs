using System;
using UnityEngine;

namespace ForgeAudio;

public sealed class AudioSustain
{
	internal readonly AudioLibrary Library;

	internal readonly string Cue;

	internal readonly Transform? Owner;

	internal readonly PlayOptions? Options;

	internal readonly Func<bool>? KeepWhile;

	internal AudioHandle? Voice;

	public bool IsActive { get; internal set; } = true;

	public AudioHandle? Current => Voice;

	internal AudioSustain(AudioLibrary library, string cue, Transform? owner, PlayOptions? options, Func<bool>? keepWhile)
	{
		Library = library;
		Cue = cue;
		Owner = owner;
		Options = options;
		KeepWhile = keepWhile;
	}

	public void Stop(float fadeSeconds = 0.15f)
	{
		Sustains.End(this, fadeSeconds);
	}
}
