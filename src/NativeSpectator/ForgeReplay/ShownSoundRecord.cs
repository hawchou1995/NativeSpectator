namespace ForgeReplay;

internal readonly record struct ShownSoundRecord(int Name, byte Place, bool Self, float X, float Y, float Z, int Variant, float Pitch, float Gain, ulong Loop);
