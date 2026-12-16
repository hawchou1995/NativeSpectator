namespace ForgeReplay;

internal sealed class PlayerStats
{
	internal int Rays;

	internal int RayHits;

	internal int BulletHits;

	internal int Kills;

	internal int Downs;

	internal int Revives;

	internal int Packs;

	internal int Landed;

	internal int Weak;

	internal int Backstabs;

	internal float BulletDamage;

	internal float MeleeDamage;

	internal float ExplosionDamage;

	internal float DamageTaken;

	internal float TakenShare;

	internal int Rescues;

	internal int Supplied;

	internal int Woken;

	internal int Mines;

	internal int Dodges;

	internal uint EstimatedKinds;

	internal bool Estimated(StatKind kind)
	{
		return (EstimatedKinds & (uint)(1 << (int)kind)) != 0;
	}
}
