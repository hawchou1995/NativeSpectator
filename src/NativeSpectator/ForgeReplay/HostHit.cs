namespace ForgeReplay;

internal readonly record struct HostHit(ushort Key, int Kind, int Slot, int Limb, bool Lethal, bool Behind, uint TakenTenths, uint Gear, uint DistanceCm, uint AgeMs);
