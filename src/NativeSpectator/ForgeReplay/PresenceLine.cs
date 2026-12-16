namespace ForgeReplay;

internal readonly record struct PresenceLine(uint TimeMs, int Slot, bool Joined, string? Name, string? Loadout);
