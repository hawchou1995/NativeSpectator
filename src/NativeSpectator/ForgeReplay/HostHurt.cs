namespace ForgeReplay;

internal readonly record struct HostHurt(int Slot, int Kind, int FromPlayer, ushort EnemyKey, uint DamageTenths, uint AgeMs);
