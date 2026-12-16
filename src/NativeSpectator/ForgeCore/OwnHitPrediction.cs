namespace ForgeCore;

public readonly record struct OwnHitPrediction(float Damage, bool Kill, uint EnemyType, bool Confirmable);
