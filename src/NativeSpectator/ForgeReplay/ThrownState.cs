namespace ForgeReplay;

internal readonly record struct ThrownState(ulong Key, int Phase, ulong Extra, float X, float Y, float Z, uint ItemId, int OwnerSlot);
