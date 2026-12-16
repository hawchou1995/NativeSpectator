namespace ForgeReplay;

internal readonly record struct TerminalSpan(ulong Key, int Slot, uint FromMs, uint ToMs);
