namespace ForgeReplay;

internal readonly record struct DamageLine(uint TimeMs, int Slot, int Kind, int Wielded, float Amount, bool Estimated, bool WeaponKnown = false);
