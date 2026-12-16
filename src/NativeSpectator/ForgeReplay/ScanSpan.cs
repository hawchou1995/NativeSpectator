namespace ForgeReplay;

internal readonly record struct ScanSpan(ulong Key, uint FromMs, long DoneMs, int Slots);
