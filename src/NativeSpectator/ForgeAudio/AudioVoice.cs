using UnityEngine;

namespace ForgeAudio;

public sealed class AudioVoice
{
	private readonly AudioLibrary _library;

	private AudioHandle? _handle;

	private AudioLibrary? _playingLibrary;

	private string? _cue;

	public Transform Anchor { get; }

	public bool Playing
	{
		get
		{
			AudioHandle handle = _handle;
			if (handle != null)
			{
				PlaybackState state = handle.State;
				if ((uint)state <= 1u)
				{
					return true;
				}
			}
			return false;
		}
	}

	internal AudioVoice(AudioLibrary library, Transform anchor)
	{
		_library = library;
		Anchor = anchor;
	}

	public bool IsPlaying(string cue)
	{
		if (Playing && _cue == cue)
		{
			return _playingLibrary == _library;
		}
		return false;
	}

	public bool IsPlaying(AudioCue cue)
	{
		if (Playing && _cue == cue.Name)
		{
			return _playingLibrary == cue.Library;
		}
		return false;
	}

	public bool Play(string cue, float gain = 1f)
	{
		return PlayIn(_library, cue, gain);
	}

	public bool Play(AudioCue cue, float gain = 1f)
	{
		return PlayIn(cue.Library, cue.Name, gain);
	}

	private bool PlayIn(AudioLibrary library, string cue, float gain)
	{
		Stop();
		_handle = library.Play(cue, Anchor, PlayOptions.OfGain(gain)).Handle;
		_cue = ((_handle != null) ? cue : null);
		_playingLibrary = ((_handle != null) ? library : null);
		return _handle != null;
	}

	public void Hold(string cue, float gain)
	{
		if (IsPlaying(cue))
		{
			_handle.SetGain(gain);
		}
		else
		{
			Play(cue, gain);
		}
	}

	public void Hold(AudioCue cue, float gain)
	{
		if (IsPlaying(cue))
		{
			_handle.SetGain(gain);
		}
		else
		{
			Play(cue, gain);
		}
	}

	public void SetGain(float gain)
	{
		if (Playing)
		{
			_handle.SetGain(gain);
		}
	}

	public void Stop(float fadeSeconds = 0f)
	{
		_handle?.Stop(fadeSeconds);
		_handle = null;
		_cue = null;
		_playingLibrary = null;
	}
}
