using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class ClientInference
{
	private readonly record struct Cause(uint TimeMs, HurtSource Source, int Entity, float X, float Y, float Z);

	private readonly record struct Noise(uint TimeMs, int Slot, float X, float Y, float Z, float Radius);

	private readonly record struct Use(uint TimeMs, int User, int Kind);

	private readonly record struct Place(uint TimeMs, int Slot);

	private readonly record struct Tongue(uint TimeMs, int Entity, float X, float Y, float Z, int Target, bool TargetRecorded);

	private readonly record struct Drop(uint TimeMs, int Slot, float Fraction, bool Placed, float X, float Y, float Z);

	private readonly record struct Wakeup(uint TimeMs, int Entity, bool Placed, float X, float Y, float Z, Hearing? Hearing, int Runners);

	internal const uint HurtBeforeMs = 1500u;

	internal const uint HurtAfterMs = 100u;

	internal const uint WakeBeforeMs = 3000u;

	internal const uint WakeAfterMs = 200u;

	internal const uint WakeTieMs = 250u;

	internal const uint UseWindowMs = 3000u;

	internal const uint MineWindowMs = 6000u;

	internal const float AttackReach = 3f;

	internal const float ExplosionReach = 8f;

	internal const float ProjectileReach = 15f;

	internal const float MineReach = 6f;

	internal const float ReviveReach = 3f;

	internal const float TongueReach = 3f;

	internal const int PackHealthBytes = 3;

	private readonly Func<ulong, Hearing?>? _hearingOf;

	private const int Downed = 7;

	private const int GrabbedByTrap = 12;

	private const int GrabbedByTank = 13;

	private const int GrabbedByPouncer = 16;

	private const int GiveResource = 5;

	private const int ConsumeResource = 6;

	private const int PlaceTripmine = 0;

	private const int Sleeping = 1;

	private const int Awake = 2;

	private readonly WorldState _state;

	private readonly NoiseRebuild _rebuild;

	private readonly int[] _health = new int[4] { -1, -1, -1, -1 };

	private readonly uint[] _lastDropMs = new uint[4];

	private readonly uint[] _grabbedMs = new uint[4];

	private readonly uint[] _downedMs = new uint[4];

	private const uint ReviveHealthMs = 4000u;

	private readonly int[] _infection = new int[4] { -1, -1, -1, -1 };

	private readonly int[,] _ammo = new int[4, 3]
	{
		{ -1, -1, -1 },
		{ -1, -1, -1 },
		{ -1, -1, -1 },
		{ -1, -1, -1 }
	};

	private readonly bool[] _healthSeen = new bool[4];

	private readonly Dictionary<int, int> _alert = new Dictionary<int, int>();

	private readonly HashSet<ulong> _mines = new HashSet<ulong>();

	private readonly List<Cause> _causes = new List<Cause>();

	private readonly List<Noise> _noises = new List<Noise>();

	private readonly List<Use> _uses = new List<Use>();

	private readonly List<Place> _places = new List<Place>();

	private readonly Dictionary<int, Tongue> _tongues = new Dictionary<int, Tongue>();

	private readonly List<Drop> _drops = new List<Drop>();

	private readonly List<Wakeup> _wakeups = new List<Wakeup>();

	private readonly List<(uint TimeMs, int Slot)> _candidates = new List<(uint, int)>();

	private uint _maxMs;

	private uint _slackMs;

	private int _causeFrom;

	private int _noiseFrom;

	private int _actionFrom;

	internal List<InferredHurt> Hurts { get; } = new List<InferredHurt>();

	internal List<InferredWake> Wakes { get; } = new List<InferredWake>();

	internal List<InferredMine> Mines { get; } = new List<InferredMine>();

	internal List<InferredPack> Packs { get; } = new List<InferredPack>();

	internal List<InferredDodge> Dodges { get; } = new List<InferredDodge>();

	internal List<InferredRevive> Revives { get; } = new List<InferredRevive>();

	internal IReadOnlyList<PlayerAction> Actions => _rebuild.Actions;

	internal static bool Grabbed(int locomotion)
	{
		if ((uint)(locomotion - 12) <= 1u || locomotion == 16)
		{
			return true;
		}
		return false;
	}

	internal ClientInference(WorldState state, Func<ulong, Hearing?>? hearingOf = null)
	{
		_state = state;
		_rebuild = new NoiseRebuild(state);
		_hearingOf = hearingOf;
	}

	private void At(uint timeMs)
	{
		if (timeMs < _maxMs)
		{
			_slackMs = Math.Max(_slackMs, _maxMs - timeMs);
		}
		else
		{
			_maxMs = timeMs;
		}
	}

	internal bool HealthSeen(int slot)
	{
		return _healthSeen[slot & 3];
	}

	internal float TakenFraction(int slot)
	{
		float num = 0f;
		foreach (InferredHurt hurt in Hurts)
		{
			if (hurt.Slot == (slot & 3))
			{
				num += hurt.Fraction;
			}
		}
		return num;
	}

	internal void Sample(uint timeMs, int entity, byte state)
	{
		At(timeMs);
		if (entity < 4)
		{
			int num = _health[entity];
			_health[entity] = state;
			_healthSeen[entity] = true;
			if (num >= 0)
			{
				if (state < num)
				{
					float x;
					float y;
					float z;
					bool placed = Where(entity, out x, out y, out z);
					_drops.Add(new Drop(timeMs, entity, (float)(num - state) / 127f, placed, x, y, z));
					_lastDropMs[entity] = timeMs;
				}
				else if (state - num >= 3 && (_downedMs[entity] == 0 || timeMs - _downedMs[entity] > 4000))
				{
					Gained(timeMs, entity, (float)(state - num) / 127f, 0, 0);
				}
			}
		}
		else
		{
			int num2 = state & 3;
			if (_alert.TryGetValue(entity, out var value) && value == 1 && num2 >= 2)
			{
				Woke(timeMs, entity);
			}
			_alert[entity] = num2;
		}
	}

	internal void Take(uint timeMs, ushort type, byte[] payload)
	{
		At(timeMs);
		_rebuild.Take(timeMs, type, new PayloadReader(payload));
		PayloadReader payloadReader = new PayloadReader(payload);
		switch (type)
		{
		case 2:
		{
			int key = (int)payloadReader.U();
			_alert.Remove(key);
			_tongues.Remove(key);
			break;
		}
		case 49:
		{
			int entity = (int)payloadReader.U();
			payloadReader.U();
			payloadReader.U();
			var (x4, y4, z4) = payloadReader.Pos();
			_causes.Add(new Cause(timeMs, HurtSource.EnemyAttack, entity, x4, y4, z4));
			break;
		}
		case 36:
		{
			int num7 = (int)payloadReader.U();
			ulong num8 = payloadReader.U();
			var (x, y, z) = payloadReader.Pos();
			switch (num8)
			{
			case 0uL:
				_causes.Add(new Cause(timeMs, HurtSource.Tongue, num7, x, y, z));
				_tongues[num7] = new Tongue(timeMs, num7, x, y, z, (int)payloadReader.U() - 1, TargetRecorded: true);
				break;
			case 1uL:
				Retracted(timeMs, num7);
				break;
			}
			break;
		}
		case 37:
			if (payloadReader.U() == 0L)
			{
				payloadReader.U();
				var (x6, y6, z6) = payloadReader.Pos();
				_causes.Add(new Cause(timeMs, HurtSource.Projectile, -1, x6, y6, z6));
			}
			break;
		case 35:
			payloadReader.U();
			var (x2, y2, z2) = payloadReader.Pos();
			_causes.Add(new Cause(timeMs, HurtSource.Explosion, -1, x2, y2, z2));
			break;
		case 40:
		{
			ulong num9 = payloadReader.U();
			payloadReader.U();
			var (x3, y3, z3) = payloadReader.Pos();
			_noises.Add(new Noise(timeMs, (num9 > 3) ? (-1) : ((int)num9), x3, y3, z3, (float)payloadReader.U() / 10f));
			break;
		}
		case 30:
		{
			int num11 = (int)payloadReader.U() & 3;
			int num12 = (int)payloadReader.U();
			bool flag;
			switch (num12)
			{
			case 0:
				_places.Add(new Place(timeMs, num11));
				return;
			case 5:
			case 6:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				_uses.Add(new Use(timeMs, num11, num12));
			}
			break;
		}
		case 34:
		{
			ulong num13 = payloadReader.U();
			ulong num14 = payloadReader.U();
			payloadReader.U();
			var (x5, y5, z5) = payloadReader.Pos();
			if (num14 == 0L && _mines.Add(num13))
			{
				Mines.Add(new InferredMine(timeMs, num13, MineOwner(timeMs, x5, y5, z5)));
			}
			break;
		}
		case 14:
		{
			int num10 = (int)payloadReader.U() & 3;
			Revives.Add(new InferredRevive(timeMs, num10, Reviver(num10)));
			break;
		}
		case 10:
		{
			int num = (int)payloadReader.U() & 3;
			int num2 = (int)payloadReader.U();
			payloadReader.U();
			int num3 = (int)payloadReader.U();
			if (num2 == 7)
			{
				_downedMs[num] = timeMs | 1u;
			}
			int num4 = 0;
			for (int i = 0; i < 3; i++)
			{
				int num5 = (int)payloadReader.U();
				if (_ammo[num, i] >= 0 && num5 > _ammo[num, i])
				{
					num4 += num5 - _ammo[num, i];
				}
				_ammo[num, i] = num5;
			}
			int num6 = ((_infection[num] >= 0 && num3 < _infection[num]) ? (_infection[num] - num3) : 0);
			_infection[num] = num3;
			if (Grabbed(num2))
			{
				_grabbedMs[num] = timeMs;
			}
			if (num4 > 0 || num6 > 0)
			{
				Gained(timeMs, num, 0f, num4, num6);
			}
			break;
		}
		}
	}

	internal void Finish()
	{
		foreach (Drop drop in _drops)
		{
			Hurts.Add(Settle(drop));
		}
		_drops.Clear();
		foreach (Wakeup wakeup in _wakeups)
		{
			Wakes.Add(Settle(wakeup));
		}
		_wakeups.Clear();
		_causes.Clear();
		_noises.Clear();
		_causeFrom = (_noiseFrom = (_actionFrom = 0));
	}

	private int From<T>(List<T> list, Func<T, uint> time, ref int from, uint timeMs, uint before)
	{
		while (from < list.Count && (long)time(list[from]) + (long)before + _slackMs < timeMs)
		{
			from++;
		}
		return from;
	}

	private bool Past(uint entryMs, uint timeMs, uint after)
	{
		return entryMs > (long)timeMs + (long)after + _slackMs;
	}

	private bool Where(int entity, out float x, out float y, out float z)
	{
		ref Pose reference = ref _state.Poses[entity];
		x = reference.X;
		y = reference.Y;
		z = reference.Z;
		return reference.Present;
	}

	private static float Squared(float ax, float ay, float az, float bx, float by, float bz)
	{
		return (ax - bx) * (ax - bx) + (ay - by) * (ay - by) + (az - bz) * (az - bz);
	}

	private InferredHurt Settle(Drop drop)
	{
		HurtSource source = HurtSource.Unknown;
		int entity = -1;
		if (drop.Placed)
		{
			float num = float.MaxValue;
			for (int i = From(_causes, (Cause c) => c.TimeMs, ref _causeFrom, drop.TimeMs, 1500u); i < _causes.Count; i++)
			{
				Cause cause = _causes[i];
				if (Past(cause.TimeMs, drop.TimeMs, 100u))
				{
					break;
				}
				if (cause.TimeMs + 1500 < drop.TimeMs || cause.TimeMs > drop.TimeMs + 100)
				{
					continue;
				}
				float num2 = cause.Source switch
				{
					HurtSource.Explosion => 8f,
					HurtSource.Projectile => 15f,
					_ => 3f,
				};
				float num3 = Squared(cause.X, cause.Y, cause.Z, drop.X, drop.Y, drop.Z);
				if (!(num3 > num2 * num2))
				{
					float num4 = (float)Math.Abs((long)drop.TimeMs - (long)cause.TimeMs) * 1000f + num3;
					if (num4 < num)
					{
						num = num4;
						source = cause.Source;
						entity = cause.Entity;
					}
				}
			}
		}
		return new InferredHurt(drop.TimeMs, drop.Slot, drop.Fraction, source, entity);
	}

	private void Woke(uint timeMs, int entity)
	{
		float x;
		float y;
		float z;
		bool flag = Where(entity, out x, out y, out z);
		(ulong, ulong, float) value;
		Hearing? hearing = ((!_state.Enemies.TryGetValue(entity, out value)) ? null : _hearingOf?.Invoke(value.Item1));
		int num = 0;
		if (flag && hearing.HasValue)
		{
			Hearing valueOrDefault = hearing.GetValueOrDefault();
			if (valueOrDefault.Movement > 0f)
			{
				for (int i = 0; i < 4; i++)
				{
					if (_rebuild.Locomotion(i) == 2 && Where(i, out var x2, out var y2, out var z2) && Squared(x2, y2, z2, x, y, z) <= valueOrDefault.Movement * valueOrDefault.Movement)
					{
						num |= 1 << i;
					}
				}
			}
		}
		_wakeups.Add(new Wakeup(timeMs, entity, flag, x, y, z, hearing, num));
	}

	private InferredWake Settle(Wakeup wake)
	{
		if (!wake.Placed)
		{
			return new InferredWake(wake.TimeMs, wake.Entity, -1, Ambiguous: false);
		}
		_candidates.Clear();
		for (int i = 0; i < 4; i++)
		{
			if ((wake.Runners & (1 << i)) != 0)
			{
				_candidates.Add((wake.TimeMs, i));
			}
		}
		for (int j = From(_noises, (Noise n) => n.TimeMs, ref _noiseFrom, wake.TimeMs, 3000u); j < _noises.Count; j++)
		{
			Noise noise = _noises[j];
			if (Past(noise.TimeMs, wake.TimeMs, 200u))
			{
				break;
			}
			if (noise.TimeMs + 3000 >= wake.TimeMs && noise.TimeMs <= wake.TimeMs + 200 && Squared(noise.X, noise.Y, noise.Z, wake.X, wake.Y, wake.Z) <= noise.Radius * noise.Radius)
			{
				_candidates.Add((noise.TimeMs, noise.Slot));
			}
		}
		Hearing? hearing = wake.Hearing;
		if (hearing.HasValue)
		{
			Hearing valueOrDefault = hearing.GetValueOrDefault();
			List<PlayerAction> actions = _rebuild.Actions;
			for (int k = From(actions, (PlayerAction a) => a.TimeMs, ref _actionFrom, wake.TimeMs, 3000u); k < actions.Count; k++)
			{
				PlayerAction playerAction = actions[k];
				if (Past(playerAction.TimeMs, wake.TimeMs, 200u))
				{
					break;
				}
				if (playerAction.TimeMs + 3000 >= wake.TimeMs && playerAction.TimeMs <= wake.TimeMs + 200)
				{
					float num = NoiseRebuild.Reach(playerAction.Action, valueOrDefault);
					if (num > 0f && !(Squared(playerAction.X, playerAction.Y, playerAction.Z, wake.X, wake.Y, wake.Z) > num * num))
					{
						_candidates.Add((playerAction.TimeMs, playerAction.Slot));
					}
				}
			}
		}
		if (_candidates.Count == 0)
		{
			return new InferredWake(wake.TimeMs, wake.Entity, -1, Ambiguous: false);
		}
		(uint, int) tuple = _candidates[0];
		foreach (var candidate in _candidates)
		{
			if (Math.Abs((long)wake.TimeMs - (long)candidate.TimeMs) < Math.Abs((long)wake.TimeMs - (long)tuple.Item1))
			{
				tuple = candidate;
			}
		}
		foreach (var candidate2 in _candidates)
		{
			if (candidate2.Slot != tuple.Item2 && Math.Abs((long)candidate2.TimeMs - (long)tuple.Item1) <= 250)
			{
				return new InferredWake(wake.TimeMs, wake.Entity, -1, Ambiguous: true);
			}
		}
		return new InferredWake(wake.TimeMs, wake.Entity, tuple.Item2, Ambiguous: false);
	}

	private int MineOwner(uint timeMs, float x, float y, float z)
	{
		int result = -1;
		long num = 0L;
		foreach (Place place in _places)
		{
			if (place.TimeMs <= timeMs && place.TimeMs + 6000 >= timeMs && Where(place.Slot, out var x2, out var y2, out var z2) && !(Squared(x2, y2, z2, x, y, z) > 36f) && place.TimeMs >= num)
			{
				num = place.TimeMs;
				result = place.Slot;
			}
		}
		return result;
	}

	private int Reviver(int downed)
	{
		if (!Where(downed, out var x, out var y, out var z))
		{
			return -1;
		}
		int result = -1;
		float num = 9f;
		for (int i = 0; i < 4; i++)
		{
			if (i != downed && _rebuild.Locomotion(i) != 7 && Where(i, out var x2, out var y2, out var z2))
			{
				float num2 = Squared(x2, y2, z2, x, y, z);
				if (num2 <= num)
				{
					num = num2;
					result = i;
				}
			}
		}
		return result;
	}

	private void Gained(uint timeMs, int receiver, float health, int ammo, int infection)
	{
		int num = _uses.Count - 1;
		while (num >= 0)
		{
			Use use = _uses[num];
			if (use.TimeMs + 3000 >= timeMs)
			{
				if (use.TimeMs <= timeMs && use.Kind == 6 == (use.User == receiver))
				{
					Packs.Add(new InferredPack(timeMs, use.User, receiver, health, ammo, infection));
					_uses.RemoveAt(num);
					break;
				}
				num--;
				continue;
			}
			break;
		}
	}

	private void Retracted(uint timeMs, int entity)
	{
		if (!_tongues.Remove(entity, out var value))
		{
			return;
		}
		int num = value.Target;
		float num2 = 9f;
		for (int i = 0; i < 4; i++)
		{
			if (value.TargetRecorded)
			{
				break;
			}
			if (Where(i, out var x, out var y, out var z))
			{
				float num3 = Squared(x, y, z, value.X, value.Y, value.Z);
				if (num3 <= num2)
				{
					num2 = num3;
					num = i;
				}
			}
		}
		if ((num >= 0 && num <= 3) || 1 == 0)
		{
			bool flag = Grabbed(_rebuild.Locomotion(num)) || (_grabbedMs[num] >= value.TimeMs && _grabbedMs[num] != 0);
			if (!((_lastDropMs[num] >= value.TimeMs && _lastDropMs[num] != 0) || flag))
			{
				Dodges.Add(new InferredDodge(timeMs, num, entity, value.TargetRecorded));
			}
		}
	}
}
