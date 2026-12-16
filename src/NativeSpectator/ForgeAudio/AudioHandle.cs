using System;
using ForgeCore;

namespace ForgeAudio;

public sealed class AudioHandle
{
	internal readonly EndGate Gate = new EndGate();

	internal Playback? Playback;

	public long Generation { get; }

	public PlaybackState State => Playback?.State ?? PlaybackState.Ended;

	public EndReason? Reason { get; private set; }

	public event Action<EndReason>? Ended;

	internal AudioHandle(long generation)
	{
		Generation = generation;
	}

	public bool Stop(float fadeSeconds = 0f)
	{
		return Engine.Control(this, fadeSeconds, ControlKind.Stop);
	}

	public bool SetGain(float gain)
	{
		return Engine.Control(this, gain, ControlKind.Gain);
	}

	internal void Finish(EndReason reason)
	{
		if (Gate.End())
		{
			Playback = null;
			Reason = reason;
			Engine.NotifyEnded(this);
		}
	}

	internal void DispatchEnded()
	{
		if (Recording.Watched)
		{
			Recording.SoundEnded(Generation);
		}
		Action<EndReason> ended = this.Ended;
		this.Ended = null;
		if (ended == null)
		{
			return;
		}
		Delegate[] invocationList = ended.GetInvocationList();
		for (int i = 0; i < invocationList.Length; i++)
		{
			Action<EndReason> action = (Action<EndReason>)invocationList[i];
			try
			{
				action(Reason.Value);
			}
			catch (Exception ex)
			{
				AudioLog.Report(AudioError.CallbackFailed, ex.ToString());
			}
		}
	}
}
