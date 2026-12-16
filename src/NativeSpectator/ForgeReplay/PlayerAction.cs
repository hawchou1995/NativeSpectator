namespace ForgeReplay;

internal readonly record struct PlayerAction(uint TimeMs, int Slot, NoiseAction Action, float X, float Y, float Z);
