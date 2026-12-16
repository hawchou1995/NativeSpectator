namespace ForgeAudio;

internal struct PlayRequest
{
	internal float Gain;

	internal float CueGain;

	internal float Pitch;

	internal float StartSeconds;

	internal int Variant;

	internal bool IsSelf;

	internal int Dimension;

	internal bool FixedDimension;

	internal object? Emitter;

	internal bool Prewarm;
}
