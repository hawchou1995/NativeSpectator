namespace ForgeReplay;

internal readonly record struct WorldEventLine(int Type, bool Accepted, int Trigger, int Layer, int Dimension, int Zone, float DelayS, float DurationS, bool Enabled, uint Sound, uint Dialogue, uint Fog, float FogTransitionS, int Count, uint Enemy, float X, float Y, float Z, string Intel, string SubHeader, string SubText, string Subtitle, string Filter);
