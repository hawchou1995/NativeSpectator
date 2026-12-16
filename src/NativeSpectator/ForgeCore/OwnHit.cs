namespace ForgeCore;

internal readonly record struct OwnHit(Dam_EnemyDamageBase? Enemy, float Damage, float Health, float HealthMax, bool Killed, uint EnemyType, long Key = 0L, float DamageDelta = 0f, int KillDelta = 0, bool ShowKill = false, int Unmatched = 0);
