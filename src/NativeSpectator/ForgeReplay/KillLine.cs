namespace ForgeReplay;

internal readonly record struct KillLine(uint TimeMs, int Killer, int Kind, ulong EnemyDataId, int Wielded, bool Exact, int Entity = -1, uint SpawnMs = 0u);
