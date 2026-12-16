namespace ForgeReplay;

internal readonly record struct InferredWake(uint TimeMs, int Entity, int NoiseSlot, bool Ambiguous);
