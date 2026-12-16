using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace ForgeReplay;

internal sealed class Analysis
{
	internal const float NearMetres = 30f;

	private WorldState? _state;

	private Timeline? _timeline;

	private Func<ulong, bool>? _notable;

	private readonly Dictionary<int, ulong> _dataOf = new Dictionary<int, ulong>();

	private readonly Dictionary<int, uint> _wokeAt = new Dictionary<int, uint>();

	private readonly Dictionary<int, int> _wakeLine = new Dictionary<int, int>();

	private readonly Dictionary<int, int> _locomotion = new Dictionary<int, int>();

	private const uint WakeSameMs = 3000u;

	private const int WakingState = 15;

	private HitMatch? _match;

	private readonly int[] _wielded = new int[4] { -1, -1, -1, -1 };

	private bool _hostLive;

	private bool _fromHost;

	private bool _hostGap;

	private readonly HostTotals[] _hosted = new HostTotals[4];

	private readonly HostTotals[] _guessed = new HostTotals[4];

	private readonly HashSet<int> _hostKilled = new HashSet<int>();

	private readonly Dictionary<int, (uint TimeMs, ulong Data, uint SpawnMs)> _pendingKills = new Dictionary<int, (uint, ulong, uint)>();

	private readonly List<int> _expired = new List<int>();

	private const uint KillWaitMs = 2000u;

	internal readonly ulong[,] AmmoPeak = new ulong[4, 3];

	private readonly Dictionary<int, int> _lastKind = new Dictionary<int, int>();

	private DamageEstimate? _estimate;

	private Action<uint, uint, int, int, float, int>? _landed;

	private const int HibernateState = 14;

	private readonly Dictionary<ulong, int> _sentryOwners = new Dictionary<ulong, int>();

	private readonly Dictionary<ulong, (int Owner, float X, float Y, float Z)> _mineOwners = new Dictionary<ulong, (int, float, float, float)>();

	private const float MineSameMetres = 1f;

	private readonly string[] _loadouts = new string[4] { "", "", "", "" };

	private uint _otherKillerMs;

	private bool _otherKiller;

	private readonly Dictionary<int, (int Slot, bool Exact)> _killer = new Dictionary<int, (int, bool)>();

	private readonly Dictionary<int, List<(uint TimeMs, int Slot, int Kind, int Wielded, float Damage)>> _readings = new Dictionary<int, List<(uint, int, int, int, float)>>();

	private readonly HashSet<int> _syncedEnemies = new HashSet<int>();

	private readonly Dictionary<int, float> _fullHealth = new Dictionary<int, float>();

	private readonly int[] _matchCounts = new int[4];

	private readonly bool[] _healthSynced = new bool[4];

	private readonly bool[] _wasDown = new bool[4];

	private readonly Dictionary<(ushort, ulong), ulong> _seen = new Dictionary<(ushort, ulong), ulong>();

	internal const float RescueMetres = 3f;

	internal const float MoveMetres = 1.5f;

	private readonly Dictionary<int, uint> _spawnMs = new Dictionary<int, uint>();

	private readonly (float X, float Y, float Z, bool Set)[] _anchor = new(float, float, float, bool)[4];

	private bool _wiped;

	private readonly bool[] _exactPacks = new bool[4];

	private bool _hasKit;

	private bool _hasReviveBy;

	private readonly PlayerKit[] _kits = new PlayerKit[4];

	private readonly uint[] _lastUseMs = new uint[4];

	private readonly uint[] _lastShotMs = new uint[4];

	private readonly bool[] _gave = new bool[4];

	private readonly bool[] _shot = new bool[4];

	private readonly bool[] _hurtSeen = new bool[4];

	private readonly HashSet<ulong> _minesCounted = new HashSet<ulong>();

	private readonly Dictionary<int, int> _wokenBy = new Dictionary<int, int>();

	private readonly List<(int Entity, uint TimeMs)> _wakesPlaced = new List<(int, uint)>();

	private const uint ShotToHitMs = 1000u;

	private const uint PackUseWindowMs = 3000u;

	private readonly List<(uint TimeMs, WakeCause Cause, float X, float Y, float Z)> _wakeSources = new List<(uint, WakeCause, float, float, float)>();

	private readonly Dictionary<ulong, ulong> _doorStatus = new Dictionary<ulong, ulong>();

	private const uint WakeSourceMs = 3000u;

	private const float DoorWakeMetres = 25f;

	private const float BlastWakeMetres = 20f;

	private const float SentryWakeMetres = 35f;

	private const int TerminalWidth = 60;

	private static readonly Regex Spacing = new Regex("<(pos|indent|space)=([0-9.]+)(%|px|em)?>|\\t", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	internal List<Marker> Markers { get; } = new List<Marker>();

	internal List<ChatLine> Chat { get; } = new List<ChatLine>();

	internal List<GameLine> GameLines { get; } = new List<GameLine>();

	internal List<NoteLine> Notes { get; } = new List<NoteLine>();

	internal List<(uint TimeMs, WorldEventLine Line)> WorldEvents { get; } = new List<(uint, WorldEventLine)>();

	internal List<PingMark> Pings { get; } = new List<PingMark>();

	internal List<TerminalText> TerminalTexts { get; } = new List<TerminalText>();

	internal List<TerminalUse> TerminalUses { get; } = new List<TerminalUse>();

	internal List<(uint TimeMs, TerminalPrint Line)> TerminalPrints { get; } = new List<(uint, TerminalPrint)>();

	internal Dictionary<ulong, (float X, float Y, float Z)> TerminalPlaces { get; } = new Dictionary<ulong, (float, float, float)>();

	internal List<ObjectiveLine> Objectives { get; } = new List<ObjectiveLine>();

	internal PlayerStats[] Players { get; } = new PlayerStats[4]
	{
		new PlayerStats(),
		new PlayerStats(),
		new PlayerStats(),
		new PlayerStats()
	};

	internal bool Exact { get; private set; }

	internal Timeline? Source => _timeline;

	internal List<StatDelta> Deltas { get; } = new List<StatDelta>();

	internal List<DamageLine> Damages { get; } = new List<DamageLine>();

	internal bool TotalsOnly { get; init; }

	internal int RecorderSlot { get; init; } = -1;

	internal List<KillLine> Kills { get; } = new List<KillLine>();

	internal List<WakeLine> Wakes { get; } = new List<WakeLine>();

	internal bool HostSeen { get; private set; }

	internal bool HostWhole
	{
		get
		{
			if (HostSeen)
			{
				return !_hostGap;
			}
			return false;
		}
	}

	internal bool Settled
	{
		get
		{
			if (!Exact)
			{
				return HostWhole;
			}
			return true;
		}
	}

	internal IReadOnlyList<EstimatedHit> EstimatedHits
	{
		get
		{
			IReadOnlyList<EstimatedHit> readOnlyList = _estimate?.Hits;
			return readOnlyList ?? Array.Empty<EstimatedHit>();
		}
	}

	internal bool Synced { get; private set; }

	internal EnemyHealthTrack HealthTrack { get; } = new EnemyHealthTrack();

	internal List<bool> Busy { get; } = new List<bool>();

	internal List<RescueLine> Rescues { get; } = new List<RescueLine>();

	internal List<uint> Wipes { get; } = new List<uint>();

	internal int SkippedEvents { get; private set; }

	internal RunReport? Report { get; private set; }

	internal string? ReportFailure { get; private set; }

	internal ClientInference? Inferred { get; private set; }

	internal List<PresenceLine> Presence { get; } = new List<PresenceLine>();

	internal List<uint> FoamLaunches { get; } = new List<uint>();

	internal bool TerminalOf(int slot, uint nowMs, out ulong terminal)
	{
		for (int num = TerminalUses.Count - 1; num >= 0; num--)
		{
			TerminalUse terminalUse = TerminalUses[num];
			if (terminalUse.TimeMs <= nowMs && terminalUse.Slot == slot)
			{
				terminal = terminalUse.Terminal;
				return true;
			}
		}
		terminal = 0uL;
		return false;
	}

	internal int TerminalScreenAt(ulong terminal, uint nowMs, int most, List<string>? into, out string typed)
	{
		typed = "";
		for (int num = TerminalTexts.Count - 1; num >= 0; num--)
		{
			TerminalText terminalText = TerminalTexts[num];
			if (terminalText.TimeMs <= nowMs && terminalText.Terminal == terminal)
			{
				if (terminalText.Typed)
				{
					typed = terminalText.Text;
				}
				break;
			}
		}
		int result = 0;
		int num2 = -1;
		for (int num3 = TerminalPrints.Count - 1; num3 >= 0; num3--)
		{
			var (num4, terminalPrint) = TerminalPrints[num3];
			if (num4 <= nowMs && terminalPrint.Key == terminal && result++ < most)
			{
				num2 = num3;
			}
		}
		if (into != null && num2 >= 0)
		{
			for (int i = num2; i < TerminalPrints.Count && TerminalPrints[i].TimeMs <= nowMs; i++)
			{
				if (TerminalPrints[i].Line.Key == terminal)
				{
					into.Add(ScreenLine(TerminalPrints[i].Line));
				}
			}
		}
		return result;
	}

	internal Analysis(bool exact)
	{
		Exact = exact;
	}

	private static void Tally(HostTotals[] into, int slot, StatKind kind, float amount)
	{
		ref HostTotals reference = ref into[slot & 3];
		long num = (long)MathF.Round(amount * 10f);
		switch (kind)
		{
		case StatKind.Bullet:
			reference.BulletTenths = (uint)Math.Max(0L, reference.BulletTenths + num);
			break;
		case StatKind.Melee:
			reference.MeleeTenths = (uint)Math.Max(0L, reference.MeleeTenths + num);
			break;
		case StatKind.Explosion:
			reference.ExplosionTenths = (uint)Math.Max(0L, reference.ExplosionTenths + num);
			break;
		case StatKind.Kill:
			reference.Kills = (uint)Math.Max(0L, reference.Kills + (long)amount);
			break;
		case StatKind.Landed:
			reference.Landed = (uint)Math.Max(0L, reference.Landed + (long)amount);
			break;
		case StatKind.Weak:
			reference.Weak = (uint)Math.Max(0L, reference.Weak + (long)amount);
			break;
		case StatKind.Backstab:
			reference.Backstabs = (uint)Math.Max(0L, reference.Backstabs + (long)amount);
			break;
		case StatKind.Woken:
			reference.Woken = (uint)Math.Max(0L, reference.Woken + (long)amount);
			break;
		case StatKind.Pack:
			reference.Packs = (uint)Math.Max(0L, reference.Packs + (long)amount);
			break;
		case StatKind.Supplied:
			reference.Supplied = (uint)Math.Max(0L, reference.Supplied + (long)amount);
			break;
		case StatKind.Taken:
		case StatKind.Down:
		case StatKind.Revive:
		case StatKind.TakenShare:
		case StatKind.Rescue:
		case StatKind.Mine:
		case StatKind.Dodge:
		case StatKind.BulletHit:
			break;
		}
	}

	internal void HostTotalsOf(Span<HostTotals> into)
	{
		for (int i = 0; i < 4; i++)
		{
			PlayerStats playerStats = Players[i];
			into[i] = new HostTotals
			{
				BulletTenths = (uint)MathF.Round(playerStats.BulletDamage * 10f),
				MeleeTenths = (uint)MathF.Round(playerStats.MeleeDamage * 10f),
				ExplosionTenths = (uint)MathF.Round(playerStats.ExplosionDamage * 10f),
				Kills = (uint)playerStats.Kills,
				Landed = (uint)playerStats.Landed,
				Weak = (uint)playerStats.Weak,
				Backstabs = (uint)playerStats.Backstabs,
				Woken = (uint)playerStats.Woken,
				Packs = (uint)playerStats.Packs,
				Supplied = (uint)playerStats.Supplied
			};
		}
	}

	private void TakeSnapshot(uint timeMs, int mask, HostTotals[] totals, bool extended)
	{
		_hostLive = true;
		HostSeen = true;
		int slot;
		for (slot = 0; slot < 4; slot++)
		{
			if (((uint)(mask >> slot) & (true ? 1u : 0u)) != 0)
			{
				HostTotals hostTotals = totals[slot];
				HostTotals hostTotals2 = _hosted[slot];
				HostTotals hostTotals3 = _guessed[slot];
				Add(StatKind.Bullet, hostTotals.BulletTenths, hostTotals2.BulletTenths, hostTotals3.BulletTenths, 10f);
				Add(StatKind.Melee, hostTotals.MeleeTenths, hostTotals2.MeleeTenths, hostTotals3.MeleeTenths, 10f);
				Add(StatKind.Explosion, hostTotals.ExplosionTenths, hostTotals2.ExplosionTenths, hostTotals3.ExplosionTenths, 10f);
				Add(StatKind.Kill, hostTotals.Kills, hostTotals2.Kills, hostTotals3.Kills, 1f);
				Add(StatKind.Landed, hostTotals.Landed, hostTotals2.Landed, hostTotals3.Landed, 1f);
				Add(StatKind.Weak, hostTotals.Weak, hostTotals2.Weak, hostTotals3.Weak, 1f);
				Add(StatKind.Backstab, hostTotals.Backstabs, hostTotals2.Backstabs, hostTotals3.Backstabs, 1f);
				Add(StatKind.Woken, hostTotals.Woken, hostTotals2.Woken, hostTotals3.Woken, 1f);
				if (extended)
				{
					Add(StatKind.Pack, hostTotals.Packs, hostTotals2.Packs, hostTotals3.Packs, 1f);
					Add(StatKind.Supplied, hostTotals.Supplied, hostTotals2.Supplied, hostTotals3.Supplied, 1f);
				}
				_hosted[slot] = hostTotals;
				_guessed[slot] = default(HostTotals);
			}
		}
		void Add(StatKind kind, long now, long was, long guess, float scale)
		{
			long num = now - was - guess;
			if (num != 0L)
			{
				Count(timeMs, slot, kind, (float)num / scale);
			}
		}
	}

	private void FlushKills(uint timeMs)
	{
		foreach (KeyValuePair<int, (uint, ulong, uint)> pendingKill in _pendingKills)
		{
			if (timeMs - pendingKill.Value.Item1 > 2000)
			{
				_expired.Add(pendingKill.Key);
			}
		}
		foreach (int item in _expired)
		{
			_pendingKills.Remove(item);
		}
		_expired.Clear();
	}

	private void CountKill(uint timeMs, int entity, int killer, bool exact, int kind, ulong data, uint spawnMs)
	{
		Count(timeMs, killer, StatKind.Kill, 1f, !exact);
		Func<ulong, bool>? notable = _notable;
		if (notable != null && notable(data))
		{
			Markers.Add(new Marker(timeMs, MarkerKind.Kill, killer));
		}
		if (!TotalsOnly)
		{
			Kills.Add(new KillLine(timeMs, killer, kind, data, _wielded[killer], exact, entity, spawnMs));
		}
	}

	private void Hurt(uint timeMs, int entity, int kind, int slot, bool weak, bool behind, bool settled, float taken, bool lethal)
	{
		_lastKind[entity] = kind;
		if (kind == 0 && _shot[slot] && timeMs - _lastShotMs[slot] <= 1000)
		{
			Count(timeMs, slot, StatKind.BulletHit, 1f);
		}
		if (kind <= 1)
		{
			Count(timeMs, slot, StatKind.Landed, 1f);
			if (weak)
			{
				Count(timeMs, slot, StatKind.Weak, 1f);
			}
			if (behind)
			{
				Count(timeMs, slot, StatKind.Backstab, 1f);
			}
		}
		if (!settled)
		{
			return;
		}
		Damaged(timeMs, slot, kind, WeaponOf(slot, kind), taken, estimated: false);
		if (!lethal)
		{
			return;
		}
		if (_fromHost && _pendingKills.Remove(entity, out (uint, ulong, uint) value))
		{
			CountKill(value.Item1, entity, slot, exact: true, kind, value.Item2, value.Item3);
			_lastKind.Remove(entity);
			return;
		}
		_killer[entity] = (slot, true);
		if (_fromHost)
		{
			_hostKilled.Add(entity);
		}
	}

	private void Busied(uint timeMs)
	{
		if (!TotalsOnly)
		{
			int num = (int)(timeMs / 1000);
			while (Busy.Count <= num)
			{
				Busy.Add(item: false);
			}
			Busy[num] = true;
		}
	}

	private void Moved(uint timeMs, int slot, float x, float y, float z)
	{
		ref(float, float, float, bool) reference = ref _anchor[slot];
		float num = x - reference.Item1;
		float num2 = y - reference.Item2;
		float num3 = z - reference.Item3;
		if (!reference.Item4 || !(num * num + num2 * num2 + num3 * num3 < 2.25f))
		{
			if (reference.Item4)
			{
				Busied(timeMs);
			}
			reference = (x, y, z, true);
		}
	}

	private void Count(uint timeMs, int slot, StatKind kind, float amount, bool estimated = false)
	{
		StatsClock.Add(Players[slot & 3], kind, amount, estimated);
		if (!TotalsOnly)
		{
			Deltas.Add(new StatDelta(timeMs, slot & 3, kind, amount, estimated));
		}
		if (_fromHost)
		{
			Tally(_hosted, slot, kind, amount);
		}
		else if (!_hostLive && !Exact && kind != StatKind.Supplied)
		{
			Tally(_guessed, slot, kind, amount);
		}
	}

	private static StatKind DamageKind(int kind)
	{
		if ((kind != 0 && kind != 3) || 1 == 0)
		{
			if (kind != 1)
			{
				return StatKind.Explosion;
			}
			return StatKind.Melee;
		}
		return StatKind.Bullet;
	}

	private int WeaponOf(int slot, int kind)
	{
		return kind switch
		{
			3 => -3,
			2 => -2,
			_ => _wielded[slot & 3],
		};
	}

	private void Damaged(uint timeMs, int slot, int kind, int wielded, float amount, bool estimated, bool weaponKnown = false)
	{
		Count(timeMs, slot, DamageKind(kind), amount, estimated);
		if (!TotalsOnly)
		{
			Damages.Add(new DamageLine(timeMs, slot & 3, kind, wielded, amount, estimated, weaponKnown));
		}
	}

	internal static Analysis Run(Timeline timeline, bool exact, int recorderSlot = -1, Func<ulong, bool>? notable = null, Func<ulong, Hearing?>? hearing = null, DamageData? damage = null, IReadOnlyList<PlayerEntry>? players = null, CancellationToken cancel = default(CancellationToken))
	{
		Analysis analysis = new Analysis(exact)
		{
			_state = timeline.State,
			_timeline = timeline,
			_notable = notable,
			RecorderSlot = recorderSlot
		};
		if (!exact)
		{
			analysis._match = new HitMatch(recorderSlot);
		}
		if (damage != null)
		{
			analysis._estimate = new DamageEstimate(damage);
		}
		if (players != null)
		{
			foreach (PlayerEntry player in players)
			{
				int slot = player.Slot;
				if (slot >= 0 && slot <= 3)
				{
					analysis._loadouts[player.Slot] = player.Loadout;
				}
			}
		}
		ClientInference inference = new ClientInference(timeline.State, hearing);
		RunReport report = new RunReport(timeline.State);
		timeline.Seek(0u);
		timeline.Advance(timeline.DurationMs, delegate(Record r)
		{
			cancel.ThrowIfCancellationRequested();
			try
			{
				analysis.Take(r.TimeMs, r.EventType, new PayloadReader(r.Payload), r.Payload);
			}
			catch (FormatException)
			{
				analysis.SkippedEvents++;
			}
			try
			{
				inference.Take(r.TimeMs, r.EventType, r.Payload);
			}
			catch (FormatException)
			{
				analysis.SkippedEvents++;
			}
			report.Take(r.TimeMs, r.EventType, r.Payload);
		}, delegate(Record r)
		{
			inference.Sample(r.TimeMs, r.Entity, r.State);
			report.Sample(r.TimeMs, r.Entity, r.State);
			if (r.Entity < 4)
			{
				analysis.Moved(r.TimeMs, r.Entity, r.X, r.Y, r.Z);
			}
		});
		analysis.Settle(timeline.DurationMs);
		inference.Finish();
		analysis.Infer(inference);
		try
		{
			report.Finish(analysis, inference, timeline.DurationMs);
			analysis.Report = report;
		}
		catch (Exception ex) when (((ex is FormatException || ex is InvalidOperationException || ex is ArgumentException || ex is IndexOutOfRangeException || ex is KeyNotFoundException) ? 1 : 0) != 0)
		{
			analysis.ReportFailure = ex.Message;
		}
		return analysis;
	}

	internal bool PacksExact(int slot)
	{
		if (!_hasKit && (slot & 3) != RecorderSlot)
		{
			return _exactPacks[slot & 3];
		}
		return true;
	}

	internal bool HurtExact(int slot)
	{
		if ((slot & 3) != RecorderSlot && (!Exact || !_hurtSeen[slot & 3]))
		{
			return _healthSynced[slot & 3];
		}
		return true;
	}

	internal bool DamageKnown(int slot)
	{
		if (!Settled && !Synced && (slot & 3) != RecorderSlot)
		{
			return _estimate != null;
		}
		return true;
	}

	internal bool KillsKnown(int slot)
	{
		if (!Settled && !Synced && (slot & 3) != RecorderSlot)
		{
			return _match != null;
		}
		return true;
	}

	internal bool HitsKnown(int slot)
	{
		if (!Settled)
		{
			return (slot & 3) == RecorderSlot;
		}
		return true;
	}

	internal bool Estimable(StatKind kind, int slot)
	{
		ClientInference inferred = Inferred;
		if (inferred == null)
		{
			return false;
		}
		switch (kind)
		{
		case StatKind.TakenShare:
			return inferred.HealthSeen(slot);
		case StatKind.Rescue:
			if (!_hasReviveBy && inferred.Revives.Count != 0)
			{
				return inferred.Revives.Exists((InferredRevive r) => r.Reviver >= 0);
			}
			return true;
		case StatKind.Woken:
			if (_wakesPlaced.Count <= 0 && inferred.Wakes.Count != 0)
			{
				return inferred.Wakes.Exists((InferredWake w) => w.NoiseSlot >= 0);
			}
			return true;
		case StatKind.Mine:
			if (_minesCounted.Count <= 0 && inferred.Mines.Count != 0)
			{
				return inferred.Mines.Exists((InferredMine m) => m.Owner >= 0);
			}
			return true;
		default:
			return true;
		}
	}

	private void Infer(ClientInference inferred)
	{
		Inferred = inferred;
		List<StatDelta> list = new List<StatDelta>();
		foreach (InferredHurt hurt in inferred.Hurts)
		{
			list.Add(new StatDelta(hurt.TimeMs, hurt.Slot, StatKind.TakenShare, hurt.Fraction, Estimated: true));
		}
		if (!_hasReviveBy)
		{
			foreach (InferredRevive revife in inferred.Revives)
			{
				if (revife.Reviver >= 0)
				{
					list.Add(new StatDelta(revife.TimeMs, revife.Reviver, StatKind.Rescue, 1f, Estimated: true));
				}
			}
		}
		foreach (InferredPack pack in inferred.Packs)
		{
			if (!PacksExact(pack.User))
			{
				list.Add(new StatDelta(pack.TimeMs, pack.User, StatKind.Pack, 1f, Estimated: true));
			}
			if (pack.User != pack.Receiver && (!_hasKit || (pack.User != RecorderSlot && !_gave[pack.User])))
			{
				list.Add(new StatDelta(pack.TimeMs, pack.Receiver, StatKind.Supplied, 1f, Estimated: true));
			}
		}
		foreach (InferredWake wake in inferred.Wakes)
		{
			if (wake.NoiseSlot < 0)
			{
				continue;
			}
			for (int i = 0; i < Wakes.Count; i++)
			{
				if (Wakes[i].Entity == wake.Entity && Wakes[i].Waker < 0 && Wakes[i].Cause == WakeCause.Unknown && Math.Abs((long)Wakes[i].TimeMs - (long)wake.TimeMs) <= 3000)
				{
					Wakes[i] = Wakes[i]with
					{
						Waker = wake.NoiseSlot,
						Cause = WakeCause.Noise
					};
					break;
				}
			}
		}
		foreach (InferredWake w in inferred.Wakes)
		{
			if (w.NoiseSlot >= 0 && !_wakesPlaced.Exists(((int Entity, uint TimeMs) e) => e.Entity == w.Entity && Math.Abs((long)e.TimeMs - (long)w.TimeMs) <= 3000))
			{
				list.Add(new StatDelta(w.TimeMs, w.NoiseSlot, StatKind.Woken, 1f, Estimated: true));
			}
		}
		foreach (InferredMine mine in inferred.Mines)
		{
			if (mine.Owner >= 0 && !_minesCounted.Contains(mine.Key))
			{
				list.Add(new StatDelta(mine.TimeMs, mine.Owner, StatKind.Mine, 1f, Estimated: true));
			}
		}
		foreach (InferredDodge dodge in inferred.Dodges)
		{
			list.Add(new StatDelta(dodge.TimeMs, dodge.Slot, StatKind.Dodge, 1f, !dodge.TargetRecorded || (!Exact && dodge.Slot != RecorderSlot)));
		}
		foreach (EstimatedHit estimatedHit in EstimatedHits)
		{
			list.Add(new StatDelta(estimatedHit.TimeMs, estimatedHit.Slot, DamageKind(estimatedHit.Kind), estimatedHit.Damage, Estimated: true));
			Damages.Add(new DamageLine(estimatedHit.TimeMs, estimatedHit.Slot, estimatedHit.Kind, estimatedHit.Wielded, estimatedHit.Damage, Estimated: true, WeaponKnown: true));
		}
		foreach (StatDelta item in list)
		{
			StatsClock.Add(Players[item.Slot & 3], item.Kind, item.Amount, item.Estimated);
		}
		List<StatDelta> collection = (from d in Deltas.Concat(list)
			orderby d.TimeMs
			select d).ToList();
		Deltas.Clear();
		Deltas.AddRange(collection);
		List<DamageLine> collection2 = Damages.OrderBy((DamageLine d) => d.TimeMs).ToList();
		Damages.Clear();
		Damages.AddRange(collection2);
	}

	internal void Take(uint timeMs, ushort type, PayloadReader read, byte[]? payload = null)
	{
		if (_match != null && _state != null && payload != null)
		{
			_match.Watch(timeMs, _state, _landed ??= EstimateSwing);
			if (type == 11)
			{
				EstimateShot(timeMs, _match.Shot(timeMs, new PayloadReader(payload), _state), payload);
			}
			else if ((type == 12 || type == 63) ? true : false)
			{
				PayloadReader payloadReader = new PayloadReader(payload);
				int num = (int)payloadReader.U() & 3;
				if (type == 63)
				{
					_match.Charge(timeMs, num, payloadReader.U() == 1);
				}
				else
				{
					_match.Swung(timeMs, num, (int)payloadReader.U(), _estimate?.MeleeOf(_loadouts[num]));
				}
			}
			else if (type == 86)
			{
				_estimate?.Boosters(new PayloadReader(payload));
			}
			else if (type == 100)
			{
				EstimateStruck(timeMs, new PayloadReader(payload));
			}
			else if ((type == 32 || type == 34) ? true : false)
			{
				Placed(type, new PayloadReader(payload));
			}
			else
			{
				switch (type)
				{
				case 33:
					EstimateSentry(timeMs, new PayloadReader(payload));
					break;
				case 35:
					EstimateBlast(timeMs, new PayloadReader(payload));
					break;
				}
			}
		}
		if (_pendingKills.Count > 0)
		{
			FlushKills(timeMs);
		}
		bool[] wasDown = _wasDown;
		_ = _seen;
		switch (type)
		{
		case 11:
		{
			int num22 = (int)read.U() & 3;
			read.U();
			read.Pos();
			read.Pos();
			Count(timeMs, num22, StatKind.Ray, 1f);
			Busied(timeMs);
			_shot[num22] = true;
			_lastShotMs[num22] = timeMs;
			bool num23 = read.U() == 1;
			ulong num24 = read.U();
			if (num23 && num24 == 2)
			{
				Count(timeMs, num22, StatKind.RayHit, 1f);
			}
			break;
		}
		case 3:
		{
			EnemyHurtEvent enemyHurtEvent = EnemyHurtEvent.Read(read);
			int entity2 = enemyHurtEvent.Entity;
			int kind = enemyHurtEvent.Kind;
			float damage = enemyHurtEvent.Damage;
			ulong attacker = enemyHurtEvent.Attacker;
			bool settled = enemyHurtEvent.Settled;
			bool lethal = enemyHurtEvent.Lethal;
			bool behind = enemyHurtEvent.Behind;
			bool lethal2 = lethal;
			bool flag4 = settled;
			ulong num27 = attacker;
			float item9 = damage;
			int num28 = kind;
			int num29 = entity2;
			int limbType = enemyHurtEvent.LimbType;
			bool weak = enemyHurtEvent.Weak;
			float taken = enemyHurtEvent.Taken;
			Busied(timeMs);
			if (num27 > 3)
			{
				break;
			}
			int num30 = (int)num27;
			if (!flag4 && _hostLive)
			{
				break;
			}
			Hurt(timeMs, num29, num28, num30, weak, behind, flag4, taken, lethal2);
			if (flag4)
			{
				break;
			}
			_match?.Hit(timeMs, num29, num30, num28);
			_estimate?.Own(num28, limbType);
			if (!_syncedEnemies.Contains(num29))
			{
				if (!_readings.TryGetValue(num29, out List<(uint, int, int, int, float)> value3))
				{
					value3 = (_readings[num29] = new List<(uint, int, int, int, float)>());
				}
				value3.Add((timeMs, num30, num28, WeaponOf(num30, num28), item9));
			}
			break;
		}
		case 90:
		{
			int num50 = (int)read.U();
			float num51 = (float)read.U() / 10f;
			float num52 = (float)read.U() / 10f;
			HealthTrack.Add(num50, timeMs, num52);
			if (Exact || _hostLive)
			{
				break;
			}
			Synced = true;
			_syncedEnemies.Add(num50);
			_readings.Remove(num50);
			_estimate?.Forget(num50);
			float num53 = num51 - num52;
			if (num53 <= 0f || _match == null)
			{
				break;
			}
			int last2;
			int lastKind2;
			int num54 = _match.Match(timeMs, num50, _matchCounts, out last2, out lastKind2);
			if (num54 == 0)
			{
				break;
			}
			int num55 = 0;
			int[] matchCounts = _matchCounts;
			foreach (int num56 in matchCounts)
			{
				num55 += num56;
			}
			for (int l = 0; l < 4; l++)
			{
				if (_matchCounts[l] > 0)
				{
					Damaged(timeMs, l, _match.KindOf[l], WeaponOf(l, _match.KindOf[l]), num53 * (float)_matchCounts[l] / (float)num55, num54 > 1);
				}
			}
			_lastKind[num50] = lastKind2;
			if (num52 <= 0f && num51 > 0f)
			{
				_killer[num50] = (last2, num54 == 1);
			}
			break;
		}
		case 1:
		{
			int num39 = (int)read.U();
			_dataOf[num39] = read.U();
			read.U();
			read.Pos();
			_spawnMs[num39] = timeMs;
			HealthTrack.Spawned(num39, timeMs);
			_fullHealth[num39] = (float)read.U() / 10f;
			break;
		}
		case 2:
		{
			int num35 = (int)read.U();
			bool flag6 = read.U() == 1;
			ulong num36 = _timeline?.GoneData ?? 0;
			OwnReadings(timeMs, num35, flag6);
			(int, bool) value4;
			bool flag7 = _killer.Remove(num35, out value4);
			uint valueOrDefault = _spawnMs.GetValueOrDefault(num35);
			if (flag6 && !flag7 && _hostLive)
			{
				_pendingKills[num35] = (timeMs, num36, valueOrDefault);
				flag7 = false;
			}
			else if (flag7 && _hostKilled.Remove(num35))
			{
				_fromHost = true;
			}
			if (flag6 && !flag7 && !_hostLive && _match != null)
			{
				int last;
				int lastKind;
				int num37 = _match.Match(timeMs, num35, _matchCounts, out last, out lastKind);
				if (num37 > 0)
				{
					value4 = (last, num37 == 1 && lastKind <= 1);
					flag7 = true;
					_lastKind[num35] = lastKind;
				}
			}
			if (flag6 && flag7)
			{
				CountKill(timeMs, num35, value4.Item1, value4.Item2, _lastKind.GetValueOrDefault(num35), num36, valueOrDefault);
			}
			_fromHost = false;
			_match?.Forget(num35);
			_lastKind.Remove(num35);
			_wokenBy.Remove(num35);
			_syncedEnemies.Remove(num35);
			_fullHealth.Remove(num35);
			_dataOf.Remove(num35);
			_spawnMs.Remove(num35);
			_wokeAt.Remove(num35);
			_wakeLine.Remove(num35);
			_locomotion.Remove(num35);
			break;
		}
		case 13:
		{
			int num32 = (int)read.U() & 3;
			read.U();
			_hurtSeen[num32] = true;
			Busied(timeMs);
			if (Exact || num32 == RecorderSlot)
			{
				Count(timeMs, num32, StatKind.Taken, (float)read.U() / 10f);
			}
			break;
		}
		case 91:
		{
			int num19 = (int)read.U() & 3;
			float num20 = (float)read.U() / 10f;
			float num21 = (float)read.U() / 10f;
			if (num19 != RecorderSlot && (!Exact || !_hurtSeen[num19]))
			{
				_healthSynced[num19] = true;
				if (num20 > num21)
				{
					Count(timeMs, num19, StatKind.Taken, num20 - num21);
				}
			}
			break;
		}
		case 10:
		{
			int num31 = (int)read.U() & 3;
			read.U();
			_wielded[num31] = (int)read.U();
			read.U();
			for (int i = 0; i < 3; i++)
			{
				AmmoPeak[num31, i] = Math.Max(AmmoPeak[num31, i], read.U());
			}
			bool flag5 = read.U() == 1;
			if (flag5 && !_wasDown[num31])
			{
				Count(timeMs, num31, StatKind.Down, 1f);
				Markers.Add(new Marker(timeMs, MarkerKind.Down, num31));
			}
			wasDown[num31] = flag5;
			Wiped(timeMs);
			break;
		}
		case 14:
		{
			int num67 = (int)read.U() & 3;
			Count(timeMs, num67, StatKind.Revive, 1f);
			Markers.Add(new Marker(timeMs, MarkerKind.Revive, num67));
			Rescued(timeMs, num67);
			break;
		}
		case 56:
		{
			int num17 = (int)read.U();
			int num18 = (int)read.U();
			_hasReviveBy = true;
			if (num18 <= 3 && num18 != num17)
			{
				Count(timeMs, num18, StatKind.Rescue, 1f);
			}
			break;
		}
		case 15:
		{
			int num60 = (int)read.U() & 3;
			_exactPacks[num60] = true;
			_lastUseMs[num60] = timeMs;
			if (!_hasKit)
			{
				Count(timeMs, num60, StatKind.Pack, 1f);
			}
			break;
		}
		case 55:
		{
			int num62 = (int)read.U() & 3;
			PlayerKit playerKit = PlayerKit.Read(read);
			PlayerKit playerKit2 = _kits[num62];
			_hasKit = true;
			_kits[num62] = playerKit;
			if (!playerKit2.Known || playerKit2.PackItem == 0 || playerKit2.PackCount <= 0)
			{
				break;
			}
			bool num63;
			if (playerKit.PackItem != playerKit2.PackItem)
			{
				if (playerKit.PackItem != 0 || _lastUseMs[num62] == 0)
				{
					break;
				}
				num63 = timeMs - _lastUseMs[num62] <= 3000;
			}
			else
			{
				num63 = playerKit.PackCount < playerKit2.PackCount;
			}
			if (num63)
			{
				Count(timeMs, num62, StatKind.Pack, 1f);
			}
			break;
		}
		case 30:
		{
			int num42 = (int)read.U() & 3;
			Busied(timeMs);
			ulong num43 = read.U();
			if ((num43 - 5 <= 1) ? true : false)
			{
				_lastUseMs[num42] = timeMs;
			}
			break;
		}
		case 57:
		{
			int num40 = (int)read.U();
			int num41 = (int)read.U();
			if (num40 <= 3 && num41 <= 3)
			{
				_gave[num40] = true;
				_lastUseMs[num40] = timeMs;
				if (num40 != num41)
				{
					Count(timeMs, num41, StatKind.Supplied, 1f);
				}
			}
			break;
		}
		case 34:
		{
			ulong item10 = read.U();
			ulong num33 = read.U();
			ulong num34 = read.U();
			if (num33 == 0L && num34 >= 1 && num34 <= 4 && _minesCounted.Add(item10))
			{
				Count(timeMs, (int)num34 - 1, StatKind.Mine, 1f);
			}
			break;
		}
		case 53:
		{
			int entity3 = (int)read.U();
			bool propagated = read.U() == 1;
			read.U();
			read.U();
			int propagator = (int)read.U() - 1;
			int detection = (int)read.U();
			bool heard = read.U() == 1;
			int player = (int)read.U() - 1;
			int action = (int)read.U();
			Waked(timeMs, entity3, propagated, propagator, detection, heard, player, action, Exact);
			break;
		}
		case 105:
		{
			int entity5 = (int)read.U();
			bool propagated2 = read.U() == 1;
			int num48 = (int)read.U();
			bool heard2 = read.U() == 1;
			int player2 = (int)read.U() - 1;
			int action2 = (int)read.U();
			int propagator2 = (int)read.U() - 1;
			ulong num49 = Math.Min(read.U(), timeMs);
			if (_hostLive)
			{
				_fromHost = true;
				Waked(timeMs - (uint)(int)num49, entity5, propagated2, propagator2, (num48 == 7) ? 255 : num48, heard2, player2, action2, count: true);
				_fromHost = false;
			}
			break;
		}
		case 104:
		{
			int entity4 = (int)read.U();
			int num44 = (int)read.U();
			int slot = (int)read.U() & 3;
			float taken2 = (float)read.U() / 10f;
			int num45 = (int)read.U();
			ulong num46 = read.U();
			read.U();
			read.U();
			ulong num47 = Math.Min(read.U(), timeMs);
			if (_hostLive)
			{
				Busied(timeMs);
				_fromHost = true;
				Hurt(timeMs - (uint)(int)num47, entity4, num44 & 3, slot, num45 == 1, (num46 & 2) != 0, settled: true, taken2, (num46 & 1) != 0);
				_fromHost = false;
			}
			break;
		}
		case 106:
		{
			bool live;
			int mask;
			bool extended;
			HostTotals[] totals = HostLink.ReadLink(read, out live, out mask, out extended);
			if (live)
			{
				_hostGap |= HostSeen && !_hostLive;
				TakeSnapshot(timeMs, mask, totals, extended);
			}
			else if (_hostLive)
			{
				_hostLive = false;
				_hostGap = true;
				_pendingKills.Clear();
			}
			break;
		}
		case 109:
		{
			int num6 = (int)read.U();
			int num7 = (int)read.U();
			int num8 = (int)read.U();
			ulong num9 = Math.Min(read.U(), timeMs);
			if (_hostLive && num6 <= 3 && num7 <= 3 && num8 <= 2)
			{
				uint num10 = timeMs - (uint)(int)num9;
				_gave[num6] = true;
				_lastUseMs[num6] = num10;
				if (num6 != num7)
				{
					_fromHost = true;
					Count(num10, num7, StatKind.Supplied, 1f);
					_fromHost = false;
				}
			}
			break;
		}
		case 110:
		{
			int num64 = (int)read.U() & 3;
			ulong num65 = Math.Min(read.U(), timeMs);
			if (_hostLive)
			{
				uint num66 = timeMs - (uint)(int)num65;
				_exactPacks[num64] = true;
				_lastUseMs[num64] = num66;
				if (!_hasKit)
				{
					_fromHost = true;
					Count(num66, num64, StatKind.Pack, 1f);
					_fromHost = false;
				}
			}
			break;
		}
		case 112:
		{
			int num57 = (int)read.U() & 3;
			bool flag9 = read.U() == 1;
			ulong num58 = Math.Min(read.U(), timeMs);
			if (_hostLive)
			{
				uint num59 = timeMs - (uint)(int)num58;
				_shot[num57] = true;
				_lastShotMs[num57] = num59;
				_fromHost = true;
				Count(num59, num57, StatKind.Ray, 1f);
				if (flag9)
				{
					Count(num59, num57, StatKind.RayHit, 1f);
				}
				_fromHost = false;
			}
			break;
		}
		case 92:
		{
			int entity = (int)read.U();
			read.U();
			read.U();
			read.U();
			bool flag3 = read.U() == 1;
			if (!Exact && !_hostLive && !WokeLately(entity, timeMs))
			{
				Woke(timeMs, entity, -1, flag3 ? WakeCause.Passed : WakeCause.Unknown, 0, -1);
			}
			break;
		}
		case 51:
		{
			int num12 = (int)read.U();
			int num13 = (int)read.U();
			int value;
			int num14 = (_locomotion.TryGetValue(num12, out value) ? value : 0);
			_locomotion[num12] = num13;
			if (!Exact && !_hostLive && num13 == 15 && num14 != 15 && !WokeLately(num12, timeMs))
			{
				Woke(timeMs, num12, -1, WakeCause.Unknown, 0, -1);
			}
			break;
		}
		case 33:
		case 35:
			_otherKiller = true;
			_otherKillerMs = timeMs;
			if (type == 33)
			{
				read.U();
				var (x2, y2, z2) = read.Pos();
				WakeSource(timeMs, WakeCause.Sentry, x2, y2, z2);
			}
			else
			{
				read.U();
				var (x3, y3, z3) = read.Pos();
				WakeSource(timeMs, WakeCause.Explosion, x3, y3, z3);
			}
			break;
		case 37:
			if (read.U() == 1)
			{
				FoamLaunches.Add(timeMs);
			}
			break;
		case 45:
		{
			int num38 = (int)read.U();
			if (num38 <= 3)
			{
				bool flag8 = read.U() == 1;
				string text5 = read.Text();
				string text6 = read.Text();
				Presence.Add(new PresenceLine(timeMs, num38, flag8, string.IsNullOrEmpty(text5) ? null : text5, string.IsNullOrWhiteSpace(text6) ? null : text6));
				if (flag8 && !string.IsNullOrEmpty(text6))
				{
					_loadouts[num38] = text6;
				}
			}
			break;
		}
		case 20:
			if (payload != null)
			{
				PayloadReader payloadReader2 = new PayloadReader(payload);
				ulong key2 = payloadReader2.U();
				ulong num15 = payloadReader2.U();
				payloadReader2.U();
				(float X, float Y, float Z) tuple3 = payloadReader2.Pos();
				float item3 = tuple3.X;
				float item4 = tuple3.Y;
				float item5 = tuple3.Z;
				ulong value2;
				bool num16 = !_doorStatus.TryGetValue(key2, out value2) || value2 != num15;
				_doorStatus[key2] = num15;
				bool flag = num16;
				if (flag)
				{
					bool flag2 = ((num15 - 10 <= 1) ? true : false);
					flag = flag2;
				}
				if (flag)
				{
					WakeSource(timeMs, WakeCause.Door, item3, item4, item5);
				}
			}
			Changed(timeMs, type, read, MarkerKind.Door, _seen);
			break;
		case 22:
			Changed(timeMs, type, read, MarkerKind.Alarm, _seen);
			break;
		case 21:
			Changed(timeMs, type, read, MarkerKind.Scan, _seen);
			break;
		case 43:
			Changed(timeMs, type, read, MarkerKind.Reactor, _seen);
			break;
		case 23:
			if (read.U() == 1)
			{
				Markers.Add(new Marker(timeMs, MarkerKind.Wave, -1));
			}
			break;
		case 24:
		{
			ulong key = read.U();
			var (num3, num4, num5) = read.Pos();
			Markers.Add(new Marker(timeMs, MarkerKind.Terminal, -1, NearestPlayer(num3, num4, num5)));
			TerminalPlaces[key] = (num3, num4, num5);
			break;
		}
		case 28:
			Markers.Add(new Marker(timeMs, MarkerKind.Checkpoint, -1));
			break;
		case 46:
			read.U();
			if (!TotalsOnly)
			{
				Exact = read.U() == 1;
				if (!Exact && _match == null)
				{
					_match = new HitMatch(RecorderSlot);
				}
			}
			break;
		case 58:
		{
			ulong num61 = read.U();
			Objectives.Add(new ObjectiveLine(timeMs, (num61 > 2) ? (-1) : ((int)num61), read.U()));
			break;
		}
		case 67:
		{
			string item11 = ReplayExtras.Intel(payload).Text;
			item11 = Untagged(item11);
			if (item11.Length > 0)
			{
				AddGameLine(new GameLine(timeMs, item11));
			}
			break;
		}
		case 65:
		{
			if (TotalsOnly)
			{
				break;
			}
			WorldEventLine worldEventLine = ReplayExtras.WorldEvent(payload);
			worldEventLine = worldEventLine with
			{
				Intel = Untagged(worldEventLine.Intel),
				SubHeader = Untagged(worldEventLine.SubHeader),
				SubText = Untagged(worldEventLine.SubText),
				Subtitle = Untagged(worldEventLine.Subtitle)
			};
			if (worldEventLine.Accepted && worldEventLine.Intel.Length + worldEventLine.SubHeader.Length + worldEventLine.SubText.Length + worldEventLine.Subtitle.Length != 0)
			{
				WorldEvents.Add((timeMs, worldEventLine));
				Markers.Add(new Marker(timeMs, MarkerKind.WorldEvent, -1));
				if (worldEventLine.Subtitle.Length > 0)
				{
					AddGameLine(new GameLine(timeMs + (uint)MathF.Round(worldEventLine.DelayS * 1000f), worldEventLine.Subtitle));
				}
			}
			break;
		}
		case 73:
		{
			TerminalPrint terminalPrint = ReplayExtras.Printed(payload);
			TerminalPrints.Add((timeMs, terminalPrint));
			if (Prefixed(terminalPrint, out string column, out string text3))
			{
				string[] array = text3.Split('\n');
				for (int j = 0; j < array.Length; j++)
				{
					TerminalTexts.Add(new TerminalText(timeMs, terminalPrint.Key, array[j].TrimEnd(), Typed: false, (j == 0) ? column : ""));
				}
				break;
			}
			string[] array2 = TerminalColumns(terminalPrint.Text).Split('\n');
			foreach (string text4 in array2)
			{
				TerminalTexts.Add(new TerminalText(timeMs, terminalPrint.Key, text4.TrimEnd(), Typed: false));
			}
			break;
		}
		case 75:
			var (terminal2, text2) = ReplayExtras.Typed(payload);
			TerminalTexts.Add(new TerminalText(timeMs, terminal2, Untagged(text2), Typed: true));
			break;
		case 74:
		{
			ulong num25 = read.U();
			read.U();
			int num26 = (int)read.U() - 1;
			var (item6, item7, item8) = read.Pos();
			TerminalPlaces[num25] = (item6, item7, item8);
			bool flag = ((num26 < 0 || num26 > 3) ? true : false);
			if (!flag && !TotalsOnly && (!TerminalOf(num26, timeMs, out var terminal) || terminal != num25))
			{
				TerminalUses.Add(new TerminalUse(timeMs, num26, num25));
			}
			break;
		}
		case 47:
			if (read.U() != 1)
			{
				string text = Untagged(read.Text());
				if (text.Length > 0)
				{
					AddGameLine(new GameLine(timeMs, text));
				}
			}
			break;
		case 41:
		{
			ulong num11 = read.U();
			var (x, y, z) = read.Pos();
			Pings.Add(new PingMark(timeMs, (num11 > 3) ? (-1) : ((int)num11), x, y, z));
			Markers.Add(new Marker(timeMs, MarkerKind.Ping, (num11 > 3) ? (-1) : ((int)num11)));
			break;
		}
		case 101:
		{
			NoteLine item2 = new NoteLine(timeMs, read.Text(), read.Text(), read.Text(), read.U() != 0);
			Notes.Add(item2);
			if (item2.Mark)
			{
				Markers.Add(new Marker(timeMs, MarkerKind.Note, -1));
			}
			break;
		}
		case 29:
		{
			ulong num2 = read.U();
			ChatLine item = new ChatLine(timeMs, (num2 > 3) ? (-1) : ((int)num2), read.Text());
			Chat.Add(item);
			Markers.Add(new Marker(timeMs, MarkerKind.Chat, item.Slot));
			break;
		}
		}
	}

	private void OwnReadings(uint timeMs, int entity, bool killed = false)
	{
		float num = 0f;
		if (_readings.Remove(entity, out List<(uint, int, int, int, float)> value))
		{
			(ulong, ulong, float) value2;
			float num2 = ((_state != null && _state.Enemies.TryGetValue(entity, out value2)) ? value2.Item3 : _fullHealth.GetValueOrDefault(entity));
			float num3 = ((num2 > 0f) ? num2 : float.MaxValue);
			foreach (var item in value)
			{
				float num4 = Math.Min(item.Item5, num3);
				num3 -= num4;
				num += num4;
				Damaged(item.Item1, item.Item2, item.Item3, item.Item4, num4, item.Item2 != RecorderSlot);
			}
		}
		_estimate?.Gone(entity, num, killed && (!_otherKiller || timeMs - _otherKillerMs > 1500));
	}

	private void Settle(uint durationMs)
	{
		if (_state != null)
		{
			_match?.Watch(durationMs, _state, _landed ??= EstimateSwing);
		}
		foreach (int item in _readings.Keys.ToList())
		{
			OwnReadings(durationMs, item);
		}
		_estimate?.Finish();
	}

	private bool Estimating(int entity, out (ulong DataId, ulong Dimension, float FullHealth) enemy)
	{
		enemy = default((ulong, ulong, float));
		if (_estimate != null && !Exact && !_hostLive && entity >= 0 && !_syncedEnemies.Contains(entity))
		{
			return _state.Enemies.TryGetValue(entity, out enemy);
		}
		return false;
	}

	private void EstimateShot(uint timeMs, int entity, byte[] payload)
	{
		if (Estimating(entity, out (ulong, ulong, float) enemy))
		{
			PayloadReader payloadReader = new PayloadReader(payload);
			int num = (int)payloadReader.U() & 3;
			ulong gun = payloadReader.U();
			(float X, float Y, float Z) tuple = payloadReader.Pos();
			float item = tuple.X;
			float item2 = tuple.Y;
			float item3 = tuple.Z;
			(float X, float Y, float Z) tuple2 = payloadReader.Pos();
			float item4 = tuple2.X;
			float item5 = tuple2.Y;
			float item6 = tuple2.Z;
			float metres = MathF.Sqrt((item4 - item) * (item4 - item) + (item5 - item2) * (item5 - item2) + (item6 - item3) * (item6 - item3));
			_estimate.Shot(timeMs, entity, enemy.Item1, enemy.Item3, num, _wielded[num], gun, metres, DamageEstimate.BackDot(_state, entity, timeMs, item4 - item, item5 - item2, item6 - item3));
		}
	}

	private void Placed(ushort type, PayloadReader read)
	{
		ulong key = read.U();
		ulong num = read.U();
		int num2 = (int)read.U() - 1;
		bool flag = num != 0;
		if (!flag)
		{
			bool flag2 = ((num2 < 0 || num2 > 3) ? true : false);
			flag = flag2;
		}
		if (!flag)
		{
			if (type == 32)
			{
				_sentryOwners[key] = num2;
				return;
			}
			var (item, item2, item3) = read.Pos();
			_mineOwners[key] = (num2, item, item2, item3);
		}
	}

	private void EstimateSentry(uint timeMs, PayloadReader read)
	{
		read.U();
		(float X, float Y, float Z) tuple = read.Pos();
		float item = tuple.X;
		float item2 = tuple.Y;
		float item3 = tuple.Z;
		ulong key = read.U();
		var (num, num2, num3) = read.Pos();
		read.U();
		ulong mode = read.U();
		if (_sentryOwners.TryGetValue(key, out var value))
		{
			float metres;
			int entity = _match.Sentry(timeMs, value, item, item2, item3, num, num2, num3, _state, out metres);
			if (Estimating(entity, out (ulong, ulong, float) enemy))
			{
				_estimate.Sentry(timeMs, entity, enemy.Item1, enemy.Item3, value, mode, metres, DamageEstimate.BackDot(_state, entity, timeMs, num, num2, num3));
			}
		}
	}

	private void EstimateBlast(uint timeMs, PayloadReader read)
	{
		ulong num = read.U();
		var (num2, num3, num4) = read.Pos();
		if (num != 0L)
		{
			return;
		}
		int num5 = -1;
		float num6 = 1f;
		foreach (var value in _mineOwners.Values)
		{
			float num7 = (value.X - num2) * (value.X - num2) + (value.Y - num3) * (value.Y - num3) + (value.Z - num4) * (value.Z - num4);
			if (num7 <= num6)
			{
				num6 = num7;
				(num5, _, _, _) = value;
			}
		}
		if (num5 < 0)
		{
			return;
		}
		float most = (float)read.U() / 10f;
		float least = (float)read.U() / 10f;
		float near = (float)read.U() / 10f;
		float num8 = (float)read.U() / 10f;
		foreach (int key in _state.Enemies.Keys)
		{
			if (!_state.Place(key, timeMs, out var x, out var y, out var z, out var _, out var _, out var _, out var _))
			{
				continue;
			}
			float num9 = MathF.Sqrt((x - num2) * (x - num2) + (y - num3) * (y - num3) + (z - num4) * (z - num4));
			if (!(num9 > num8))
			{
				_match.Hit(timeMs, key, num5, 2);
				if (Estimating(key, out (ulong, ulong, float) enemy))
				{
					_estimate.Blast(timeMs, key, enemy.Item1, enemy.Item3, num5, num9, near, num8, most, least);
				}
			}
		}
	}

	private void EstimateStruck(uint timeMs, PayloadReader read)
	{
		int num = (int)read.U() - 1;
		var (num2, num3, num4) = read.Pos();
		if ((num >= 0 && num <= 3) || 1 == 0)
		{
			int kind;
			float held;
			int num5 = _match.Struck(timeMs, num, num2, num3, num4, _state, out kind, out held);
			if (Estimating(num5, out (ulong, ulong, float) enemy))
			{
				float x;
				float y;
				float z;
				float qx;
				float qy;
				float qz;
				float qw;
				float backDot = (_state.Place(num, timeMs, out x, out y, out z, out qx, out qy, out qz, out qw) ? DamageEstimate.BackDot(_state, num5, timeMs, num2 - x, num3 - y, num4 - z) : (-1f));
				_estimate.Swing(timeMs, num5, enemy.Item1, enemy.Item3, num, _wielded[num], kind, held, _estimate.MeleeOf(_loadouts[num]), backDot, _locomotion.GetValueOrDefault(num5) == 14, struck: true);
			}
		}
	}

	private void EstimateSwing(uint swungMs, uint timeMs, int slot, int kind, float held, int entity)
	{
		if (Estimating(entity, out (ulong, ulong, float) enemy) && _state.Place(slot, timeMs, out var x, out var y, out var z, out var qx, out var qy, out var qz, out var qw) && _state.Place(entity, timeMs, out var x2, out var y2, out var z2, out qw, out qz, out qy, out qx))
		{
			_estimate.Swing(timeMs, entity, enemy.Item1, enemy.Item3, slot, _wielded[slot], kind, held, _estimate.MeleeOf(_loadouts[slot]), DamageEstimate.BackDot(_state, entity, timeMs, x2 - x, y2 - y, z2 - z), _locomotion.GetValueOrDefault(entity) == 14);
		}
	}

	private void AddGameLine(GameLine line)
	{
		int num = GameLines.Count;
		while (num > 0 && GameLines[num - 1].TimeMs > line.TimeMs)
		{
			num--;
		}
		GameLines.Insert(num, line);
	}

	private void Wiped(uint timeMs)
	{
		if (_state == null || TotalsOnly)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < 4; i++)
		{
			if (_state.Poses[i].Present)
			{
				num++;
				if (_wasDown[i])
				{
					num2++;
				}
			}
		}
		bool flag = num > 0 && num2 == num;
		if (flag && !_wiped)
		{
			Wipes.Add(timeMs);
		}
		_wiped = flag;
	}

	private void Rescued(uint timeMs, int revived)
	{
		if (_state == null || TotalsOnly)
		{
			return;
		}
		ref Pose reference = ref _state.Poses[revived];
		int num = -1;
		float num2 = 9f;
		for (int i = 0; i < 4; i++)
		{
			ref Pose reference2 = ref _state.Poses[i];
			if (i != revived && reference2.Present && !_wasDown[i])
			{
				float num3 = reference2.X - reference.X;
				float num4 = reference2.Y - reference.Y;
				float num5 = reference2.Z - reference.Z;
				float num6 = num3 * num3 + num4 * num4 + num5 * num5;
				if (num6 <= num2)
				{
					num2 = num6;
					num = i;
				}
			}
		}
		Rescues.Add(new RescueLine(timeMs, revived, num, (num < 0) ? 1f : ((float)(int)_state.Poses[num].State / 127f)));
	}

	private void WakeSource(uint timeMs, WakeCause cause, float x, float y, float z)
	{
		if (!TotalsOnly)
		{
			_wakeSources.Add((timeMs, cause, x, y, z));
			if (_wakeSources.Count > 256)
			{
				_wakeSources.RemoveRange(0, 128);
			}
		}
	}

	private WakeCause SourceOf(uint timeMs, int entity)
	{
		if (_state == null || !_state.Place(entity, timeMs, out var x, out var y, out var z, out var _, out var _, out var _, out var _))
		{
			return WakeCause.Unknown;
		}
		WakeCause result = WakeCause.Unknown;
		float num = float.MaxValue;
		for (int num2 = _wakeSources.Count - 1; num2 >= 0; num2--)
		{
			(uint, WakeCause, float, float, float) tuple = _wakeSources[num2];
			if (tuple.Item1 <= timeMs)
			{
				if (timeMs - tuple.Item1 > 3000)
				{
					break;
				}
				float num3 = ((tuple.Item2 == WakeCause.Door) ? 25f : ((tuple.Item2 == WakeCause.Explosion) ? 20f : 35f));
				float num4 = MathF.Sqrt((tuple.Item3 - x) * (tuple.Item3 - x) + (tuple.Item4 - y) * (tuple.Item4 - y) + (tuple.Item5 - z) * (tuple.Item5 - z));
				if (num4 <= num3 && num4 < num)
				{
					num = num4;
					result = tuple.Item2;
				}
			}
		}
		return result;
	}

	private bool WokeLately(int entity, uint timeMs)
	{
		if (_wokeAt.TryGetValue(entity, out var value) && timeMs >= value)
		{
			return timeMs - value <= 3000;
		}
		return false;
	}

	private void Waked(uint timeMs, int entity, bool propagated, int propagator, int detection, bool heard, int player, int action, bool count)
	{
		if (player > 3)
		{
			player = -1;
		}
		WakeCause wakeCause = (heard ? WakeCause.Noise : ((propagated || detection == 5) ? WakeCause.Passed : (detection switch
		{
			2 => WakeCause.Sensed,
			4 => WakeCause.Damage,
			_ => WakeCause.Unknown,
		})));
		Woke(timeMs, entity, player, wakeCause, (wakeCause == WakeCause.Sensed) ? action : 0, propagated ? propagator : (-1));
		if (!count)
		{
			return;
		}
		int value;
		int num = ((propagated && propagator >= 0 && _wokenBy.TryGetValue(propagator, out value)) ? value : player);
		if (num >= 0)
		{
			_wokenBy[entity] = num;
			if (!TotalsOnly)
			{
				_wakesPlaced.Add((entity, timeMs));
			}
			Count(timeMs, num, StatKind.Woken, 1f);
		}
	}

	private void Woke(uint timeMs, int entity, int waker, WakeCause cause, int action, int root)
	{
		_wokeAt[entity] = timeMs;
		if (!TotalsOnly)
		{
			if (cause == WakeCause.Unknown)
			{
				cause = SourceOf(timeMs, entity);
			}
			if (root >= 0 && _wakeLine.TryGetValue(root, out var value))
			{
				Wakes[value] = Wakes[value]with
				{
					Chain = Wakes[value].Chain + 1
				};
				_wakeLine[entity] = value;
			}
			else
			{
				_wakeLine[entity] = Wakes.Count;
				Wakes.Add(new WakeLine(timeMs, entity, (_state != null && _state.Enemies.TryGetValue(entity, out (ulong, ulong, float) value2)) ? value2.Item1 : _dataOf.GetValueOrDefault(entity), waker, cause, action, 0));
			}
		}
	}

	internal static string Untagged(string text)
	{
		return Regex.Replace(text, "<[^>]*>", "").Trim();
	}

	internal static bool Prefixed(TerminalPrint line, out string column, out string text)
	{
		int type = line.Type;
		bool flag = (uint)(type - 253) <= 1u;
		int num = (flag ? line.Text.IndexOf('\t') : (-1));
		column = ((num < 0) ? "" : Untagged(line.Text.Substring(0, num)));
		text = ((num < 0) ? "" : TerminalColumns(line.Text.Substring(num + 1).Replace("\\n", "\n")));
		return num >= 0;
	}

	internal static string ScreenLine(TerminalPrint line)
	{
		if (!Prefixed(line, out string column, out string text))
		{
			return line.Text;
		}
		int num = Math.Max(16, column.Length + 2);
		return column.PadRight(num) + text.Replace("\n", "\n" + new string(' ', num));
	}

	internal static string TerminalColumns(string text)
	{
		string[] array = text.Split('\n');
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i];
			StringBuilder stringBuilder = new StringBuilder();
			int num = 0;
			foreach (Match item in Spacing.Matches(text2))
			{
				stringBuilder.Append(Regex.Replace(text2.Substring(num, item.Index - num), "<[^>]*>", ""));
				num = item.Index + item.Length;
				int num2 = stringBuilder.Length + 2;
				if (item.Groups[2].Success && float.TryParse(item.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					string value = item.Groups[3].Value;
					int num3 = ((value == "%") ? ((int)MathF.Round(result * 60f / 100f)) : ((value == "px") ? ((int)MathF.Round(result / 10f)) : ((int)MathF.Round(result * 1.5f))));
					num2 = (item.Groups[1].Value.Equals("pos", StringComparison.OrdinalIgnoreCase) ? Math.Max(num2, num3) : Math.Max(num2, stringBuilder.Length + num3));
				}
				else if (item.Value == "\t")
				{
					num2 = (((stringBuilder.Length / 8 + 1) * 8 < stringBuilder.Length + 2) ? (stringBuilder.Length + 2) : ((stringBuilder.Length / 8 + 1) * 8));
				}
				stringBuilder.Append(' ', num2 - stringBuilder.Length);
			}
			stringBuilder.Append(Regex.Replace(text2.Substring(num), "<[^>]*>", ""));
			array[i] = stringBuilder.ToString();
		}
		return string.Join("\n", array).Trim();
	}

	private void Changed(uint timeMs, ushort type, PayloadReader read, MarkerKind kind, Dictionary<(ushort, ulong), ulong> seen)
	{
		ulong item = read.U();
		ulong num = read.U();
		if (!seen.TryGetValue((type, item), out var value) || value != num)
		{
			seen[(type, item)] = num;
			read.U();
			var (x, y, z) = read.Pos();
			Markers.Add(new Marker(timeMs, kind, -1, NearestPlayer(x, y, z)));
		}
	}

	private int NearestPlayer(float x, float y, float z)
	{
		if (_state == null)
		{
			return -1;
		}
		int result = -1;
		float num = 900f;
		for (int i = 0; i < 4; i++)
		{
			ref Pose reference = ref _state.Poses[i];
			if (reference.Present)
			{
				float num2 = reference.X - x;
				float num3 = reference.Y - y;
				float num4 = reference.Z - z;
				float num5 = num2 * num2 + num3 * num3 + num4 * num4;
				if (num5 <= num)
				{
					num = num5;
					result = i;
				}
			}
		}
		return result;
	}
}
