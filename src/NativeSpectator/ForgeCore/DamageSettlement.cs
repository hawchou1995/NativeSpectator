namespace ForgeCore;

public readonly record struct DamageSettlement(float HealthBefore, float HealthAfter)
{
	public float Dealt => HealthBefore - HealthAfter;
}
