namespace ForgeReplay;

internal readonly record struct InferredHurt(uint TimeMs, int Slot, float Fraction, HurtSource Source, int Entity);
