namespace ForgeCore;

public readonly record struct OwnHitCorrection(float DamageDelta, int KillDelta, bool ShowKill, uint EnemyType, bool ShowHit = false);
