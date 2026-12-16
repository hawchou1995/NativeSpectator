namespace ForgeReplay;

internal readonly record struct DownLine(uint TimeMs, int Slot, DownCause Cause, int Grab, ulong EnemyDataId, int Attacker, uint DownMs, bool Rescued, int Reviver, bool Estimated);
