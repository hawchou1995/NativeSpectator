namespace ForgeReplay;

internal readonly record struct InferredDodge(uint TimeMs, int Slot, int Entity, bool TargetRecorded = false);
