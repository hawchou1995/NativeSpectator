namespace ForgeReplay;

internal readonly record struct SessionLine(uint TimeMs, SessionKind Kind, int Slot);
