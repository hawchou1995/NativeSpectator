namespace ForgeAudio;

internal readonly record struct SyncRequest(ulong Library, ulong Cue, SyncPlace Place, float X, float Y, float Z, float Gain, float CueGain, float Pitch, float StartSeconds, int Dimension, int Variant);
