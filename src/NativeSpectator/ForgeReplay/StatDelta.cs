namespace ForgeReplay;

internal readonly record struct StatDelta(uint TimeMs, int Slot, StatKind Kind, float Amount, bool Estimated = false);
