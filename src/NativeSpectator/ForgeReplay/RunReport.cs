using System;
using System.Collections.Generic;
using System.Linq;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class RunReport
{
	private readonly record struct Hit(uint TimeMs, int Entity, int Slot, int Kind, bool Settled, bool Lethal, bool Weak, bool Behind, int Wielded);

	private readonly record struct Hurt(uint TimeMs, int Slot, int Kind, ulong EnemyDataId, int AttackerPlayer, float Damage);

	private readonly record struct ShotAt(uint TimeMs, int Slot, int Wielded, bool Aimed, int Hit);

	internal const uint CauseWindowMs = 3000u;

	internal const uint SentryMatchMs = 120u;

	internal const uint WaveCapMs = 90000u;

	internal const uint TensionStepMs = 1000u;

	private const int GrabbedByTrap = 12;

	private const int GrabbedByTank = 13;

	private const int GrabbedByPouncer = 16;

	private readonly WorldState _state;

	internal readonly float[,] FriendlyDamage = new float[4, 4];

	internal readonly int[] FriendlyShots = new int[4];

	internal readonly bool[] HurtKnown = new bool[4];

	internal readonly uint[] DownMsOf = new uint[4];

	internal readonly int[] RescuedOf = new int[4];

	internal readonly uint[] RescueMsOf = new uint[4];

	internal uint TeamDownMs;

	internal readonly Series[,] Ammo = new Series[4, 3];

	internal readonly int[,] AmmoUsed = new int[4, 3];

	internal readonly int[,] AmmoGained = new int[4, 3];

	internal readonly int[] AmmoPickups = new int[4];

	internal readonly int[,] Gave = new int[4, 3];

	internal readonly int[,] Got = new int[4, 3];

	internal readonly float[] HealedShare = new float[4];

	internal readonly float[] InfectionCleared = new float[4];

	internal readonly int[] AmmoRestored = new int[4];

	internal int PeakTension;

	internal int SkippedEvents;

	internal uint PeakTensionMs;

	internal int FiercestWave = -1;

	internal readonly int[] SentriesPlaced = new int[4];

	internal readonly int[] MinesPlaced = new int[4];

	internal readonly int[] FoamFired = new int[4];

	internal readonly float[] SentryDamage = new float[4];

	internal readonly int[] SentryKills = new int[4];

	internal bool SentryEstimated;

	internal readonly int[] BoxesBy = new int[4];

	internal readonly int[] PackPickupsBy = new int[4];

	internal readonly Series[] Health = new Series[4]
	{
		new Series(),
		new Series(),
		new Series(),
		new Series()
	};

	internal readonly Series[] Infection = new Series[4]
	{
		new Series(),
		new Series(),
		new Series(),
		new Series()
	};

	internal readonly Series[] Stamina = new Series[4]
	{
		new Series(),
		new Series(),
		new Series(),
		new Series()
	};

	internal uint DurationMs;

	private readonly List<Hit> _hits = new List<Hit>();

	private readonly List<Hurt> _hurts = new List<Hurt>();

	private readonly List<ShotAt> _shots = new List<ShotAt>();

	private readonly List<(uint TimeMs, int Slot, int Locomotion)> _grabs = new List<(uint, int, int)>();

	private readonly List<(uint TimeMs, int Target, int Source)> _reviveBy = new List<(uint, int, int)>();

	private readonly List<(uint TimeMs, int Slot, bool Up, bool Revived)> _downEdges = new List<(uint, int, bool, bool)>();

	private readonly List<uint>[] _sentryShots = new List<uint>[4]
	{
		new List<uint>(),
		new List<uint>(),
		new List<uint>(),
		new List<uint>()
	};

	private readonly Dictionary<ulong, int> _sentryOwner = new Dictionary<ulong, int>();

	private readonly HashSet<ulong> _sentriesSeen = new HashSet<ulong>();

	private readonly HashSet<ulong> _foamSeen = new HashSet<ulong>();

	private readonly HashSet<ulong> _minesSeen = new HashSet<ulong>();

	private readonly Dictionary<int, List<(uint SpawnMs, ulong DataId)>> _spawns = new Dictionary<int, List<(uint, ulong)>>();

	private readonly HashSet<int> _live = new HashSet<int>();

	private readonly Dictionary<int, uint> _firstHit = new Dictionary<int, uint>();

	private readonly Dictionary<(ushort, ulong), ulong> _stateSeen = new Dictionary<(ushort, ulong), ulong>();

	private readonly int[] _wielded = new int[4] { -1, -1, -1, -1 };

	private readonly bool[] _down = new bool[4];

	private readonly bool[] _aiming = new bool[4];

	private readonly bool[] _aimFromEvent = new bool[4];

	private readonly int[,] _lastAmmo = new int[4, 3];

	private readonly (int Dimension, int Layer, int Zone)?[] _in = new(int, int, int)?[4];

	private readonly Dictionary<ulong, (uint From, int Slots, long Done)> _scanning = new Dictionary<ulong, (uint, int, long)>();

	private readonly Dictionary<ulong, (int Slot, uint From)> _terminalOpen = new Dictionary<ulong, (int, uint)>();

	private readonly uint[] _packItem = new uint[4];

	private uint _nextTension;

	private int _wave = -1;

	private bool _anyAiming;

	internal bool FriendlyFireKnown => HurtKnown.Any((bool k) => k);

	internal List<DownLine> Downs { get; } = new List<DownLine>();

	internal Dictionary<(int Slot, int Wielded), WeaponStat> Weapons { get; } = new Dictionary<(int, int), WeaponStat>();

	internal Dictionary<ulong, EnemyTypeStat> Enemies { get; } = new Dictionary<ulong, EnemyTypeStat>();

	internal List<ushort> Tension { get; } = new List<ushort>();

	internal Dictionary<(int Dimension, int Layer, int Zone), ZoneStat> Zones { get; } = new Dictionary<(int, int, int), ZoneStat>();

	internal List<DoorOpen> Doors { get; } = new List<DoorOpen>();

	internal List<ScanSpan> Scans { get; } = new List<ScanSpan>();

	internal List<TerminalSpan> TerminalSpans { get; } = new List<TerminalSpan>();

	internal List<ObjectiveSpan> ObjectiveSpans { get; } = new List<ObjectiveSpan>();

	internal List<WaveStat> Waves { get; } = new List<WaveStat>();

	internal List<SessionLine> Session { get; } = new List<SessionLine>();

	internal List<(uint TimeMs, ulong Key, int Slot)> BoxesOpened { get; } = new List<(uint, ulong, int)>();

	internal List<(uint TimeMs, int Slot, uint Item)> PackPickups { get; } = new List<(uint, int, uint)>();

	internal RunReport(WorldState state)
	{
		_state = state;
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				Ammo[i, j] = new Series();
				_lastAmmo[i, j] = -1;
			}
		}
	}

	private ulong DataAt(int entity, uint timeMs)
	{
		if (!_spawns.TryGetValue(entity, out List<(uint, ulong)> value))
		{
			return 0uL;
		}
		ulong result = 0uL;
		foreach (var (num, num2) in value)
		{
			if (num > timeMs)
			{
				break;
			}
			result = num2;
		}
		return result;
	}

	internal void Sample(uint timeMs, int entity, byte state)
	{
		if (entity < 4)
		{
			Health[entity].Add(timeMs, state);
		}
		if (entity >= 4)
		{
			Seen(entity, timeMs);
		}
		Tick(timeMs);
	}

	private void Seen(int entity, uint timeMs)
	{
		if (!_live.Contains(entity) && _state.Enemies.TryGetValue(entity, out (ulong, ulong, float) value))
		{
			_live.Add(entity);
			if (!_spawns.TryGetValue(entity, out List<(uint, ulong)> value2))
			{
				value2 = (_spawns[entity] = new List<(uint, ulong)>());
			}
			value2.Add((timeMs, value.Item1));
			Type(value.Item1).Appeared++;
			int num = ActiveWave(timeMs);
			if (num >= 0)
			{
				Waves[num].Spawned++;
			}
		}
	}

	private void Tick(uint timeMs)
	{
		while (timeMs >= _nextTension)
		{
			int num = 0;
			foreach (KeyValuePair<int, (ulong, ulong, float)> enemy in _state.Enemies)
			{
				enemy.Deconstruct(out var key, out var _);
				int num2 = key;
				ref Pose reference = ref _state.Poses[num2];
				if (reference.Present && EnemyAlerts.Settle((EnemyAlert)(reference.State & 3u), _state.EnemyLocomotion[num2]) == EnemyAlert.Hunting)
				{
					num++;
				}
			}
			Tension.Add((ushort)Math.Min(num, 65535));
			if (num > PeakTension)
			{
				PeakTension = num;
				PeakTensionMs = _nextTension;
			}
			_nextTension += 1000u;
		}
	}

	internal void Take(uint timeMs, ushort type, byte[] payload)
	{
		Tick(timeMs);
		try
		{
			TakeEvent(timeMs, type, payload);
		}
		catch (FormatException)
		{
			SkippedEvents++;
		}
	}

	private void TakeEvent(uint timeMs, ushort type, byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		if ((uint)(type - 2) <= 1u)
		{
			Seen((int)PayloadReader.Over(payload).U(), timeMs);
		}
		else if (type == 13)
		{
			PayloadReader payloadReader2 = PayloadReader.Over(payload);
			payloadReader2.U();
			payloadReader2.U();
			payloadReader2.U();
			ulong num = payloadReader2.U();
			if (num != 0)
			{
				Seen((int)num - 1, timeMs);
			}
		}
		payloadReader = PayloadReader.Over(payload);
		switch (type)
		{
		case 3:
		{
			EnemyHurtEvent enemyHurtEvent = EnemyHurtEvent.Read(payloadReader);
			int entity = enemyHurtEvent.Entity;
			int kind3 = enemyHurtEvent.Kind;
			ulong attacker = enemyHurtEvent.Attacker;
			bool settled = enemyHurtEvent.Settled;
			bool lethal = enemyHurtEvent.Lethal;
			bool weak = enemyHurtEvent.Weak;
			bool behind = enemyHurtEvent.Behind;
			bool weak2 = weak;
			bool lethal2 = lethal;
			bool flag2 = settled;
			ulong num25 = attacker;
			int num26 = kind3;
			int num27 = entity;
			float taken = enemyHurtEvent.Taken;
			float overkill = enemyHurtEvent.Overkill;
			float metres = enemyHurtEvent.Metres;
			float num28 = overkill;
			float num29 = taken;
			if (num25 <= 3)
			{
				int num30 = (int)num25;
				ulong data = DataAt(num27, timeMs);
				_firstHit.TryAdd(num27, timeMs);
				_hits.Add(new Hit(timeMs, num27, num30, num26, flag2, lethal2, weak2, behind, (num26 == 2) ? (-2) : _wielded[num30]));
				EnemyTypeStat enemyTypeStat = Type(data);
				if (flag2)
				{
					enemyTypeStat.HealthTaken += num29;
					enemyTypeStat.Overkill += num28;
				}
				if (metres >= 0f && num26 <= 1)
				{
					enemyTypeStat.DistMetres += metres;
					enemyTypeStat.DistCount++;
				}
			}
			break;
		}
		case 2:
		{
			int num31 = (int)payloadReader.U();
			bool num32 = payloadReader.U() == 1;
			ulong data2 = DataAt(num31, timeMs);
			EnemyTypeStat enemyTypeStat2 = Type(data2);
			if (num32)
			{
				enemyTypeStat2.Killed++;
				if (_firstHit.TryGetValue(num31, out var value4))
				{
					enemyTypeStat2.TtkMs += timeMs - value4;
					enemyTypeStat2.TtkCount++;
				}
				int num33 = ActiveWave(timeMs);
				if (num33 >= 0)
				{
					Waves[num33].Killed++;
				}
			}
			else
			{
				enemyTypeStat2.Escaped++;
			}
			_live.Remove(num31);
			_firstHit.Remove(num31);
			break;
		}
		case 11:
		{
			int num52 = (int)payloadReader.U() & 3;
			payloadReader.U();
			payloadReader.Pos();
			payloadReader.Pos();
			payloadReader.U();
			int num53 = (int)payloadReader.U();
			_shots.Add(new ShotAt(timeMs, num52, _wielded[num52], _aiming[num52], num53));
			if (num53 == 3)
			{
				FriendlyShots[num52]++;
			}
			break;
		}
		case 13:
		{
			int num20 = (int)payloadReader.U() & 3;
			int kind2 = (int)payloadReader.U();
			float num21 = (float)payloadReader.U() / 10f;
			ulong num22 = payloadReader.U();
			int num23 = (int)payloadReader.U() - 1;
			HurtKnown[num20] = true;
			ulong enemyDataId2 = ((num22 != 0) ? DataAt((int)num22 - 1, timeMs) : 0);
			if (num23 >= 0 && num23 <= 3 && num23 != num20)
			{
				FriendlyDamage[num20, num23] += num21;
			}
			_hurts.Add(new Hurt(timeMs, num20, kind2, enemyDataId2, (num23 >= 0 && num23 <= 3 && num23 != num20) ? num23 : (-1), num21));
			int num24 = ActiveWave(timeMs);
			if (num24 >= 0)
			{
				Waves[num24].DamageTaken += num21;
			}
			break;
		}
		case 111:
		{
			int num5 = (int)payloadReader.U() & 3;
			int kind = (int)payloadReader.U();
			float num6 = (float)payloadReader.U() / 10f;
			int num7 = (int)payloadReader.U() - 1;
			int num8 = (int)payloadReader.U() - 1;
			ulong num9 = Math.Min(payloadReader.U(), timeMs);
			uint timeMs2 = timeMs - (uint)(int)num9;
			HurtKnown[num5] = true;
			ulong enemyDataId = ((num8 >= 0) ? DataAt(num8, timeMs2) : 0);
			if (num7 >= 0 && num7 <= 3 && num7 != num5)
			{
				FriendlyDamage[num5, num7] += num6;
			}
			_hurts.Add(new Hurt(timeMs2, num5, kind, enemyDataId, (num7 >= 0 && num7 <= 3 && num7 != num5) ? num7 : (-1), num6));
			int num10 = ActiveWave(timeMs2);
			if (num10 >= 0)
			{
				Waves[num10].DamageTaken += num6;
			}
			break;
		}
		case 10:
		{
			int num45 = (int)payloadReader.U() & 3;
			int num46 = (int)payloadReader.U();
			_wielded[num45] = (int)payloadReader.U();
			int value7 = (int)payloadReader.U();
			bool flag3 = false;
			for (int i = 0; i < 3; i++)
			{
				int num47 = (int)payloadReader.U();
				int num48 = _lastAmmo[num45, i];
				if (num48 >= 0 && num47 < num48)
				{
					AmmoUsed[num45, i] += num48 - num47;
				}
				else if (num48 >= 0 && num47 > num48)
				{
					AmmoGained[num45, i] += num47 - num48;
					flag3 = true;
				}
				_lastAmmo[num45, i] = num47;
				Ammo[num45, i].Add(timeMs, num47);
			}
			bool flag4 = payloadReader.U() == 1;
			if (flag3)
			{
				AmmoPickups[num45]++;
			}
			Infection[num45].Add(timeMs, value7);
			if (((uint)(num46 - 12) <= 1u || num46 == 16) ? true : false)
			{
				_grabs.Add((timeMs, num45, num46));
			}
			if (flag4 != _down[num45])
			{
				_down[num45] = flag4;
				_downEdges.Add((timeMs, num45, !flag4, false));
				if (flag4 && ActiveWave(timeMs) >= 0)
				{
					Waves[ActiveWave(timeMs)].Downs++;
				}
			}
			break;
		}
		case 14:
			_downEdges.Add((timeMs, (int)payloadReader.U() & 3, true, true));
			break;
		case 56:
			_reviveBy.Add((timeMs, (int)payloadReader.U(), (int)payloadReader.U()));
			break;
		case 62:
		{
			int num59 = (int)payloadReader.U() & 3;
			payloadReader.U();
			payloadReader.U();
			bool flag5 = payloadReader.U() == 1;
			if (!_aimFromEvent[num59])
			{
				_aiming[num59] = flag5;
				_anyAiming = true;
			}
			int num60 = (int)payloadReader.U() - 1;
			if (num60 >= 0)
			{
				Stamina[num59].Add(timeMs, num60);
			}
			break;
		}
		case 108:
		{
			int num57 = (int)payloadReader.U() & 3;
			_aiming[num57] = payloadReader.U() == 1;
			_anyAiming = true;
			_aimFromEvent[num57] = true;
			break;
		}
		case 57:
		{
			int num54 = (int)payloadReader.U();
			int num55 = (int)payloadReader.U();
			int num56 = (int)payloadReader.U();
			if (num54 <= 3 && num55 <= 3 && num56 <= 2)
			{
				Gave[num54, num56]++;
				if (num54 != num55)
				{
					Got[num55, num56]++;
				}
			}
			break;
		}
		case 109:
		{
			int num49 = (int)payloadReader.U();
			int num50 = (int)payloadReader.U();
			int num51 = (int)payloadReader.U();
			payloadReader.U();
			if (num49 <= 3 && num50 <= 3 && num51 <= 2)
			{
				Gave[num49, num51]++;
				if (num49 != num50)
				{
					Got[num50, num51]++;
				}
			}
			break;
		}
		case 55:
		{
			int num58 = (int)payloadReader.U() & 3;
			PlayerKit playerKit = PlayerKit.Read(payloadReader);
			if (playerKit.PackItem != 0 && playerKit.PackItem != _packItem[num58])
			{
				PackPickups.Add((timeMs, num58, playerKit.PackItem));
				PackPickupsBy[num58]++;
			}
			_packItem[num58] = playerKit.PackItem;
			break;
		}
		case 20:
		{
			ulong num12 = payloadReader.U();
			ulong num13 = payloadReader.U();
			payloadReader.U();
			payloadReader.Pos();
			int num14 = (int)payloadReader.U() - 1;
			bool flag = ((num13 == 10 || num13 == 16) ? true : false);
			if (flag && _stateSeen.TryAdd((type, num12), num13))
			{
				Doors.Add(new DoorOpen(timeMs, num12, (num14 >= 0 && num14 <= 3) ? num14 : (-1)));
			}
			break;
		}
		case 21:
		{
			ulong key3 = payloadReader.U();
			payloadReader.U();
			ulong num37 = payloadReader.U();
			int num38 = (int)(num37 & 0xFF);
			int num39 = (int)((num37 >> 8) & 0xF);
			if (num38 > 0)
			{
				if (!_scanning.TryGetValue(key3, out (uint, int, long) value5))
				{
					value5 = (timeMs, 0, -1L);
				}
				value5.Item2 |= num39;
				if (num38 >= 100 && value5.Item3 < 0)
				{
					value5.Item3 = timeMs;
				}
				_scanning[key3] = value5;
			}
			break;
		}
		case 74:
		{
			ulong key = payloadReader.U();
			payloadReader.U();
			int num11 = (int)payloadReader.U() - 1;
			if (_terminalOpen.TryGetValue(key, out (int, uint) value) && value.Item1 != num11)
			{
				TerminalSpans.Add(new TerminalSpan(key, value.Item1, value.Item2, timeMs));
				_terminalOpen.Remove(key);
			}
			if (num11 >= 0 && num11 <= 3 && !_terminalOpen.ContainsKey(key))
			{
				_terminalOpen[key] = (num11, timeMs);
			}
			break;
		}
		case 23:
		{
			bool num4 = payloadReader.U() == 1;
			ulong waveId = payloadReader.U();
			if (num4)
			{
				CloseWave(timeMs, ended: false);
				WaveStat waveStat = new WaveStat
				{
					StartMs = timeMs,
					WaveId = waveId
				};
				waveStat.SettingsId = payloadReader.U();
				waveStat.PopulationId = payloadReader.U();
				Waves.Add(waveStat);
				_wave = Waves.Count - 1;
			}
			else
			{
				CloseWave(timeMs, ended: true);
			}
			break;
		}
		case 88:
		{
			int num40 = (int)payloadReader.U() & 3;
			int num41 = (int)payloadReader.U();
			int num42 = (int)payloadReader.U() - 1;
			int num43 = (int)payloadReader.U();
			Leave(num40, timeMs);
			if (num42 < 0)
			{
				_in[num40] = null;
				break;
			}
			(int, int, int) tuple2 = (num41, num43, num42);
			_in[num40] = tuple2;
			if (!Zones.TryGetValue(tuple2, out ZoneStat value6))
			{
				Dictionary<(int Dimension, int Layer, int Zone), ZoneStat> zones = Zones;
				ZoneStat obj = new ZoneStat
				{
					Dimension = num41,
					Layer = num43,
					Zone = num42,
					FirstSlot = num40,
					FirstMs = timeMs
				};
				value6 = obj;
				zones[tuple2] = obj;
				for (int num44 = Doors.Count - 1; num44 >= 0; num44--)
				{
					if (Doors[num44].Slot >= 0 && timeMs - Doors[num44].TimeMs <= 120000 && Doors[num44].TimeMs <= timeMs)
					{
						value6.OpenedBy = Doors[num44].Slot;
						break;
					}
				}
			}
			if (value6.Occupants++ == 0)
			{
				value6.SinceMs = timeMs;
			}
			break;
		}
		case 42:
		{
			ulong item3 = payloadReader.U();
			ulong num17 = payloadReader.U();
			payloadReader.U();
			(float X, float Y, float Z) tuple = payloadReader.Pos();
			float item4 = tuple.X;
			float item5 = tuple.Y;
			float item6 = tuple.Z;
			ulong value2;
			bool num18 = num17 == 3 && (!_stateSeen.TryGetValue((type, item3), out value2) || value2 != 3);
			_stateSeen[(type, item3)] = num17;
			if (num18)
			{
				int num19 = Nearest(item4, item5, item6);
				BoxesOpened.Add((timeMs, item3, num19));
				if (num19 >= 0)
				{
					BoxesBy[num19]++;
				}
			}
			break;
		}
		case 45:
		{
			int num61 = (int)payloadReader.U();
			if (num61 <= 3)
			{
				Session.Add(new SessionLine(timeMs, (payloadReader.U() != 1) ? SessionKind.Left : SessionKind.Joined, num61));
			}
			break;
		}
		case 28:
			Session.Add(new SessionLine(timeMs, (payloadReader.U() == 1) ? SessionKind.CheckpointReloaded : SessionKind.CheckpointReached, -1));
			break;
		case 46:
			Session.Add(new SessionLine(timeMs, SessionKind.HostChanged, (int)payloadReader.U()));
			break;
		case 32:
		{
			ulong num34 = payloadReader.U();
			ulong num35 = payloadReader.U();
			int num36 = (int)payloadReader.U() - 1;
			if ((num36 >= 0 && num36 <= 3) || 1 == 0)
			{
				_sentryOwner[num34] = num36;
				if (num35 == 0L && _sentriesSeen.Add(num34))
				{
					SentriesPlaced[num36]++;
				}
			}
			break;
		}
		case 33:
		{
			payloadReader.U();
			payloadReader.Pos();
			ulong key2 = payloadReader.U();
			if (_sentryOwner.TryGetValue(key2, out var value3))
			{
				_sentryShots[value3].Add(timeMs);
			}
			break;
		}
		case 34:
		{
			ulong item2 = payloadReader.U();
			ulong num15 = payloadReader.U();
			int num16 = (int)payloadReader.U() - 1;
			if (num15 == 0L && num16 >= 0 && num16 <= 3 && _minesSeen.Add(item2))
			{
				MinesPlaced[num16]++;
			}
			break;
		}
		case 61:
		{
			ulong item = payloadReader.U();
			ulong num2 = payloadReader.U();
			payloadReader.U();
			payloadReader.Pos();
			payloadReader.Pos();
			payloadReader.U();
			payloadReader.U();
			payloadReader.U();
			payloadReader.U();
			int num3 = (int)payloadReader.U() - 1;
			if (num2 == 0L && num3 >= 0 && num3 <= 3 && _foamSeen.Add(item))
			{
				FoamFired[num3]++;
			}
			break;
		}
		}
	}

	private int ActiveWave(uint timeMs)
	{
		if (_wave < 0 || timeMs - Waves[_wave].StartMs > 90000)
		{
			return -1;
		}
		return _wave;
	}

	private EnemyTypeStat Type(ulong data)
	{
		if (!Enemies.TryGetValue(data, out EnemyTypeStat value))
		{
			Dictionary<ulong, EnemyTypeStat> enemies = Enemies;
			EnemyTypeStat obj = new EnemyTypeStat
			{
				DataId = data
			};
			value = obj;
			enemies[data] = obj;
		}
		return value;
	}

	private void CloseWave(uint timeMs, bool ended)
	{
		if (_wave >= 0)
		{
			WaveStat waveStat = Waves[_wave];
			waveStat.EndMs = timeMs;
			waveStat.Ended = ended;
			_wave = -1;
		}
	}

	private void Leave(int slot, uint timeMs)
	{
		(int, int, int)? tuple = _in[slot];
		if (!tuple.HasValue)
		{
			return;
		}
		(int, int, int) valueOrDefault = tuple.GetValueOrDefault();
		if (Zones.TryGetValue(valueOrDefault, out ZoneStat value))
		{
			if (--value.Occupants == 0)
			{
				value.StayMs += timeMs - value.SinceMs;
			}
			_in[slot] = null;
		}
	}

	private int Nearest(float x, float y, float z)
	{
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

	internal void Finish(Analysis analysis, ClientInference? inferred, uint durationMs)
	{
		DurationMs = durationMs;
		Tick(durationMs);
		for (int i = 0; i < 4; i++)
		{
			Leave(i, durationMs);
		}
		foreach (ZoneStat value3 in Zones.Values)
		{
			if (value3.Occupants > 0)
			{
				value3.StayMs += durationMs - value3.SinceMs;
				value3.Occupants = 0;
			}
		}
		ulong key;
		foreach (KeyValuePair<ulong, (uint, int, long)> item in _scanning)
		{
			item.Deconstruct(out key, out var value);
			ulong key2 = key;
			(uint, int, long) tuple = value;
			Scans.Add(new ScanSpan(key2, tuple.Item1, tuple.Item3, tuple.Item2));
		}
		foreach (KeyValuePair<ulong, (int, uint)> item2 in _terminalOpen)
		{
			item2.Deconstruct(out key, out var value2);
			ulong key3 = key;
			(int, uint) tuple2 = value2;
			TerminalSpans.Add(new TerminalSpan(key3, tuple2.Item1, tuple2.Item2, durationMs));
		}
		TerminalSpans.Sort((TerminalSpan a, TerminalSpan b) => a.FromMs.CompareTo(b.FromMs));
		Scans.Sort((ScanSpan a, ScanSpan b) => a.FromMs.CompareTo(b.FromMs));
		int val;
		if (Waves.Count <= 0)
		{
			val = (int)durationMs;
		}
		else
		{
			List<WaveStat> waves = Waves;
			val = (int)(waves[waves.Count - 1].StartMs + 90000);
		}
		CloseWave(Math.Min(durationMs, (uint)val), ended: false);
		for (int j = 0; j < Waves.Count; j++)
		{
			WaveStat waveStat = Waves[j];
			if (!waveStat.Ended)
			{
				uint val2 = waveStat.StartMs + 90000;
				waveStat.EndMs = Math.Min(Math.Min(val2, durationMs), (j + 1 < Waves.Count) ? Waves[j + 1].StartMs : durationMs);
			}
		}
		for (int k = 0; k < Waves.Count; k++)
		{
			if (FiercestWave < 0 || Waves[k].Spawned > Waves[FiercestWave].Spawned)
			{
				FiercestWave = k;
			}
		}
		ObjectiveSpansOf(analysis);
		DownsOf(inferred, durationMs);
		WeaponsOf(analysis);
		if (inferred == null)
		{
			return;
		}
		foreach (InferredPack pack in inferred.Packs)
		{
			HealedShare[pack.Receiver & 3] += pack.HealthFraction;
			AmmoRestored[pack.Receiver & 3] += pack.AmmoGained;
			InfectionCleared[pack.Receiver & 3] += pack.InfectionRemoved;
		}
	}

	private void ObjectiveSpansOf(Analysis analysis)
	{
		long[] array = new long[3] { -1L, -1L, -1L };
		foreach (ObjectiveLine objective in analysis.Objectives)
		{
			int layer = objective.Layer;
			if ((layer >= 0 && layer <= 2) || 1 == 0)
			{
				ulong status = objective.Status;
				bool flag = status != 0 && status < 40;
				if (flag && array[objective.Layer] < 0)
				{
					array[objective.Layer] = objective.TimeMs;
				}
				else if (!flag && array[objective.Layer] >= 0)
				{
					ObjectiveSpans.Add(new ObjectiveSpan(objective.Layer, (uint)array[objective.Layer], objective.TimeMs));
					array[objective.Layer] = -1L;
				}
			}
		}
		for (int i = 0; i < 3; i++)
		{
			if (array[i] >= 0 && DurationMs > array[i])
			{
				ObjectiveSpans.Add(new ObjectiveSpan(i, (uint)array[i], DurationMs));
			}
		}
	}

	private void DownsOf(ClientInference? inferred, uint durationMs)
	{
		long[] array = new long[4] { -1L, -1L, -1L, -1L };
		foreach (var (num, num2, flag, flag2) in _downEdges.OrderBy(((uint TimeMs, int Slot, bool Up, bool Revived) e) => e.TimeMs))
		{
			if (!flag)
			{
				if (array[num2] < 0)
				{
					array[num2] = num;
				}
			}
			else if (array[num2] < 0)
			{
				if (flag2)
				{
					MarkRescued(num2, num);
				}
			}
			else
			{
				AddDown(num2, (uint)array[num2], num, flag2 || Revived(num2, num), inferred);
				array[num2] = -1L;
			}
		}
		for (int i = 0; i < 4; i++)
		{
			if (array[i] >= 0)
			{
				AddDown(i, (uint)array[i], durationMs, rescued: false, inferred);
			}
		}
		Downs.Sort((DownLine a, DownLine b) => a.TimeMs.CompareTo(b.TimeMs));
		for (int j = 0; j < 4; j++)
		{
			foreach (DownLine down in Downs)
			{
				if (down.Slot == j)
				{
					DownMsOf[j] += down.DownMs;
					if (down.Rescued)
					{
						RescuedOf[j]++;
						RescueMsOf[j] += down.DownMs;
					}
				}
			}
			TeamDownMs += DownMsOf[j];
		}
	}

	private bool Revived(int slot, uint upMs)
	{
		return _downEdges.Exists(((uint TimeMs, int Slot, bool Up, bool Revived) e) => e.Revived && e.Slot == slot && e.TimeMs >= upMs && e.TimeMs - upMs <= 500);
	}

	private void MarkRescued(int slot, uint reviveMs)
	{
		for (int num = Downs.Count - 1; num >= 0; num--)
		{
			if (Downs[num].Slot == slot)
			{
				if (!Downs[num].Rescued && reviveMs - (Downs[num].TimeMs + Downs[num].DownMs) <= 500)
				{
					Downs[num] = Downs[num]with
					{
						Rescued = true
					};
				}
				break;
			}
		}
	}

	private void AddDown(int slot, uint fromMs, uint toMs, bool rescued, ClientInference? inferred)
	{
		DownCause cause = DownCause.Unknown;
		ulong enemyDataId = 0uL;
		int attacker = -1;
		bool estimated = false;
		int num = 0;
		uint num2 = ((fromMs > 3000) ? (fromMs - 3000) : 0u);
		if (HurtKnown[slot])
		{
			Hurt hurt = default(Hurt);
			bool flag = false;
			foreach (Hurt hurt2 in _hurts)
			{
				if (hurt2.Slot == slot && hurt2.TimeMs >= num2 && hurt2.TimeMs <= fromMs && (!flag || hurt2.TimeMs >= hurt.TimeMs))
				{
					hurt = hurt2;
					flag = true;
				}
			}
			if (flag)
			{
				DownCause downCause = ((hurt.AttackerPlayer >= 0) ? DownCause.Bullet : (hurt.Kind switch
				{
					0 => DownCause.Bullet,
					1 => DownCause.Melee,
					2 => DownCause.Explosion,
					3 => DownCause.Tongue,
					4 => DownCause.Projectile,
					5 => DownCause.Fall,
					_ => DownCause.Other,
				}));
				cause = downCause;
				enemyDataId = hurt.EnemyDataId;
				attacker = hurt.AttackerPlayer;
			}
		}
		else if (inferred != null)
		{
			InferredHurt inferredHurt = default(InferredHurt);
			bool flag2 = false;
			foreach (InferredHurt hurt3 in inferred.Hurts)
			{
				if (hurt3.Slot == slot && hurt3.TimeMs >= num2 && hurt3.TimeMs <= fromMs && (!flag2 || hurt3.Fraction >= inferredHurt.Fraction))
				{
					inferredHurt = hurt3;
					flag2 = true;
				}
			}
			if (flag2)
			{
				estimated = true;
				cause = inferredHurt.Source switch
				{
					HurtSource.EnemyAttack => DownCause.Melee,
					HurtSource.Tongue => DownCause.Tongue,
					HurtSource.Projectile => DownCause.Projectile,
					HurtSource.Explosion => DownCause.Explosion,
					_ => DownCause.Unknown,
				};
				enemyDataId = ((inferredHurt.Entity >= 0) ? DataAt(inferredHurt.Entity, inferredHurt.TimeMs) : 0);
			}
		}
		foreach (var grab in _grabs)
		{
			if (grab.Slot == slot && grab.TimeMs + 3000 >= fromMs && grab.TimeMs <= fromMs)
			{
				num = grab.Locomotion;
			}
		}
		if (num != 0)
		{
			cause = DownCause.Grabbed;
		}
		int reviver = -1;
		if (rescued)
		{
			foreach (var item2 in _reviveBy)
			{
				if (item2.Target == slot && item2.TimeMs + 500 >= toMs && item2.TimeMs <= toMs + 500)
				{
					int item = item2.Source;
					reviver = ((item >= 0 && item <= 3) ? item2.Source : (-1));
				}
			}
		}
		Downs.Add(new DownLine(fromMs, slot, cause, num, enemyDataId, attacker, toMs - fromMs, rescued, reviver, estimated));
	}

	private void WeaponsOf(Analysis analysis)
	{
		int recorderSlot = analysis.RecorderSlot;
		List<uint>[] shotTimes = new List<uint>[4];
		for (int j = 0; j < 4; j++)
		{
			shotTimes[j] = new List<uint>();
		}
		foreach (ShotAt shot in _shots)
		{
			shotTimes[shot.Slot].Add(shot.TimeMs);
			WeaponStat weaponStat = Of(shot.Slot, shot.Wielded);
			weaponStat.Shots++;
			if (shot.Hit == 2)
			{
				weaponStat.Hits++;
			}
			if (shot.Slot == recorderSlot && _anyAiming)
			{
				weaponStat.AimKnown = true;
				if (shot.Aimed)
				{
					weaponStat.AimedShots++;
				}
			}
		}
		Dictionary<int, List<uint>> dictionary = new Dictionary<int, List<uint>>();
		foreach (Hit hit in _hits)
		{
			int num = hit.Wielded;
			if (hit.Kind == 0 && SentryBullet(hit.Slot, hit.TimeMs))
			{
				num = -3;
				if (hit.Lethal && hit.Settled)
				{
					if (!dictionary.TryGetValue(hit.Entity, out var value))
					{
						value = (dictionary[hit.Entity] = new List<uint>());
					}
					value.Add(hit.TimeMs);
				}
				Of(hit.Slot, num).Hits++;
			}
			WeaponStat weaponStat2 = Of(hit.Slot, num);
			if (num == -3)
			{
				weaponStat2.Estimated = true;
				SentryEstimated = true;
			}
			else if (hit.Kind <= 1)
			{
				if (hit.Weak)
				{
					weaponStat2.Weak++;
				}
				if (hit.Behind)
				{
					weaponStat2.Backstabs++;
				}
			}
		}
		foreach (DamageLine damage in analysis.Damages)
		{
			int num2 = ((!damage.WeaponKnown && damage.Kind == 0 && SentryBullet(damage.Slot, damage.TimeMs)) ? (-3) : damage.Wielded);
			WeaponStat weaponStat3 = Of(damage.Slot, num2);
			weaponStat3.Damage += damage.Amount;
			if (damage.Estimated)
			{
				weaponStat3.Estimated = true;
			}
			if (num2 == -3)
			{
				weaponStat3.Estimated = true;
				SentryEstimated = true;
				SentryDamage[damage.Slot] += damage.Amount;
			}
		}
		foreach (KillLine i in analysis.Kills)
		{
			int num3 = i.Killer & 3;
			int num4 = ((i.Kind == 2) ? (-2) : ((i.Kind == 3) ? (-3) : i.Wielded));
			if (i.Kind == 3)
			{
				SentryKills[num3]++;
			}
			if (i.Kind == 0 && dictionary.TryGetValue(i.Entity, out var value2) && value2.Exists(delegate(uint t)
			{
				long num5 = (long)i.TimeMs - (long)t;
				return num5 >= -50 && num5 <= 50;
			}))
			{
				SentryKills[num3]++;
				num4 = -3;
			}
			WeaponStat weaponStat4 = Of(num3, num4);
			weaponStat4.Kills++;
			if (!i.Exact || num4 == -3)
			{
				weaponStat4.Estimated = true;
			}
		}
		WeaponStat Of(int slot, int wielded)
		{
			if (!Weapons.TryGetValue((slot, wielded), out WeaponStat value3))
			{
				Dictionary<(int Slot, int Wielded), WeaponStat> weapons = Weapons;
				(int, int) key = (slot, wielded);
				WeaponStat obj = new WeaponStat
				{
					Slot = slot,
					Wielded = wielded
				};
				value3 = obj;
				weapons[key] = obj;
			}
			return value3;
		}
		bool SentryBullet(int slot, uint timeMs)
		{
			if (NearIn(_sentryShots[slot], timeMs))
			{
				return !NearIn(shotTimes[slot], timeMs);
			}
			return false;
		}
	}

	private static bool NearIn(List<uint> sorted, uint t)
	{
		int num = 0;
		int num2 = sorted.Count - 1;
		while (num <= num2)
		{
			int num3 = (num + num2) / 2;
			if (sorted[num3] + 120 < t)
			{
				num = num3 + 1;
				continue;
			}
			if (sorted[num3] > t + 120)
			{
				num2 = num3 - 1;
				continue;
			}
			return true;
		}
		return false;
	}

	internal bool Danger(out uint timeMs, out int hunters)
	{
		timeMs = PeakTensionMs;
		hunters = PeakTension;
		return PeakTension > 0;
	}

	internal List<WeaponStat> WeaponsOfSlot(int slot)
	{
		return (from w in Weapons.Values
			where w.Slot == slot
			orderby w.Damage descending
			select w).ToList();
	}

	internal List<EnemyTypeStat> EnemyTypes()
	{
		return (from t in Enemies.Values
			where t.DataId != 0
			orderby t.Killed + t.Escaped descending
			select t).ToList();
	}

	internal List<EnemyTypeStat> EnemyTypes(Func<ulong, string> name)
	{
		Func<ulong, string> name2 = name;
		return (from t in (from t in EnemyTypes()
				group t by name2(t.DataId)).Select(delegate(IGrouping<string, EnemyTypeStat> g)
			{
				EnemyTypeStat enemyTypeStat = new EnemyTypeStat
				{
					DataId = g.OrderByDescending((EnemyTypeStat t) => t.Appeared).First().DataId
				};
				foreach (EnemyTypeStat item in g)
				{
					enemyTypeStat.Appeared += item.Appeared;
					enemyTypeStat.Killed += item.Killed;
					enemyTypeStat.Escaped += item.Escaped;
					enemyTypeStat.TtkCount += item.TtkCount;
					enemyTypeStat.DistCount += item.DistCount;
					enemyTypeStat.TtkMs += item.TtkMs;
					enemyTypeStat.DistMetres += item.DistMetres;
					enemyTypeStat.HealthTaken += item.HealthTaken;
					enemyTypeStat.Overkill += item.Overkill;
				}
				return enemyTypeStat;
			})
			orderby t.Killed + t.Escaped descending
			select t).ToList();
	}
}
