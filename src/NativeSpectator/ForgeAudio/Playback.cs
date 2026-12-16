using UnityEngine;

namespace ForgeAudio;

internal sealed class Playback
{
	internal readonly AudioHandle Handle;

	internal readonly CueHandle Cue;

	internal readonly Emitter Emitter;

	internal readonly AudioClip Clip;

	internal readonly bool Spatial;

	internal readonly int LogicalSlot;

	internal PlaybackState State;

	internal OneShotProgress Progress;

	internal Vector3 Position;

	internal float Gain;

	internal float Pitch;

	internal float Attenuation;

	internal float Audibility;

	internal float Occlusion = 1f;

	internal float OcclusionTarget = 1f;

	internal float Duck = 1f;

	internal float DuckTarget = 1f;

	internal float CueGain = 1f;

	internal bool Prewarm;

	internal bool TargetLost;

	internal Vector3 PlacedAt;

	internal float Doppler = 1f;

	internal Vector3 PrevPosition;

	internal bool HasPrev;

	internal double LastDoppler;

	internal EndReason FadeReason = EndReason.Stopped;

	internal double Phase;

	internal double LastTick;

	internal double Started;

	internal double FadeStart;

	internal double FadeEnd;

	internal int RealSlot = -1;

	internal AudioCategory Category => Cue.Bus.Category;

	internal VoiceRank Rank => new VoiceRank(Cue.Definition.Priority, Audibility, Started, VoicePolicy.Group(Category, Cue.Definition.Loop, Cue.Definition.Priority));

	internal Playback(AudioHandle handle, CueHandle cue, Emitter emitter, AudioClip clip, bool spatial, int logicalSlot, float gain, float pitch, float phase, double now)
	{
		Handle = handle;
		Cue = cue;
		Emitter = emitter;
		Clip = clip;
		Spatial = spatial;
		LogicalSlot = logicalSlot;
		Gain = gain;
		Pitch = pitch;
		Phase = phase;
		LastTick = (Started = now);
	}
}
