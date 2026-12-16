using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class StatsClock
{
	private readonly Analysis _analysis;

	private int _next;

	private uint _last;

	internal PlayerStats[] Players { get; private set; } = new PlayerStats[4]
	{
		new PlayerStats(),
		new PlayerStats(),
		new PlayerStats(),
		new PlayerStats()
	};

	internal StatsClock(Analysis analysis)
	{
		_analysis = analysis;
	}

	internal static void Add(PlayerStats p, StatKind kind, float amount, bool estimated = false)
	{
		if (estimated)
		{
			p.EstimatedKinds |= (uint)(1 << (int)kind);
		}
		switch (kind)
		{
		case StatKind.Ray:
			p.Rays += (int)amount;
			break;
		case StatKind.RayHit:
			p.RayHits += (int)amount;
			break;
		case StatKind.BulletHit:
			p.BulletHits += (int)amount;
			break;
		case StatKind.Bullet:
			p.BulletDamage += amount;
			break;
		case StatKind.Melee:
			p.MeleeDamage += amount;
			break;
		case StatKind.Explosion:
			p.ExplosionDamage += amount;
			break;
		case StatKind.Taken:
			p.DamageTaken += amount;
			break;
		case StatKind.Kill:
			p.Kills += (int)amount;
			break;
		case StatKind.Down:
			p.Downs += (int)amount;
			break;
		case StatKind.Revive:
			p.Revives += (int)amount;
			break;
		case StatKind.Pack:
			p.Packs += (int)amount;
			break;
		case StatKind.TakenShare:
			p.TakenShare += amount;
			break;
		case StatKind.Rescue:
			p.Rescues += (int)amount;
			break;
		case StatKind.Supplied:
			p.Supplied += (int)amount;
			break;
		case StatKind.Woken:
			p.Woken += (int)amount;
			break;
		case StatKind.Mine:
			p.Mines += (int)amount;
			break;
		case StatKind.Dodge:
			p.Dodges += (int)amount;
			break;
		case StatKind.Landed:
			p.Landed += (int)amount;
			break;
		case StatKind.Weak:
			p.Weak += (int)amount;
			break;
		case StatKind.Backstab:
			p.Backstabs += (int)amount;
			break;
		}
	}

	internal bool Advance(uint nowMs)
	{
		bool result = false;
		if (nowMs < _last)
		{
			Players = new PlayerStats[4]
			{
				new PlayerStats(),
				new PlayerStats(),
				new PlayerStats(),
				new PlayerStats()
			};
			_next = 0;
			result = true;
		}
		_last = nowMs;
		List<StatDelta> deltas = _analysis.Deltas;
		while (_next < deltas.Count && deltas[_next].TimeMs <= nowMs)
		{
			StatDelta statDelta = deltas[_next++];
			Add(Players[statDelta.Slot], statDelta.Kind, statDelta.Amount, statDelta.Estimated);
			result = true;
		}
		return result;
	}
}
