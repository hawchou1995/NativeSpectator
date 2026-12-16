using Agents;
using UnityEngine;

namespace ForgeCore;

public sealed class EnemyDamageCall
{
	public Dam_EnemyDamageBase Receiver { get; }

	public float Damage { get; set; }

	public Agent? Source { get; }

	public Vector3 Position { get; }

	public Vector3 Direction { get; }

	public ES_HitreactType Hitreact { get; }

	public bool TryForceHitreact { get; }

	public int LimbId { get; }

	public float StaggerDamageMulti { get; }

	public DamageNoiseLevel NoiseLevel { get; }

	public uint GearCategoryId { get; }

	public bool Unruled { get; }

	public bool Applied { get; internal set; }

	public EnemyDamageCall(Dam_EnemyDamageBase receiver, float damage, Agent? source, Vector3 position, Vector3 direction, ES_HitreactType hitreact, bool tryForceHitreact, int limbId, float staggerDamageMulti, DamageNoiseLevel noiseLevel, uint gearCategoryId)
	{
		Receiver = receiver;
		Damage = damage;
		Source = source;
		Position = position;
		Direction = direction;
		Hitreact = hitreact;
		TryForceHitreact = tryForceHitreact;
		LimbId = limbId;
		StaggerDamageMulti = staggerDamageMulti;
		NoiseLevel = noiseLevel;
		GearCategoryId = gearCategoryId;
		Unruled = Combat.TakeKill(receiver);
	}
}
