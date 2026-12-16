namespace ForgeReplay;

internal readonly record struct Marker(uint TimeMs, MarkerKind Kind, int Slot, int Near = -1);
