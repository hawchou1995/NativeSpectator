using System;
using System.Collections.Generic;
using Enemies;
using HawReplayAudio;
using HawReplayFoundation;
using HawReplayVisual;
using GameData;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace ForgeReplay;

internal static class EventPresenter
{
	private const uint HurtVoiceGapMs = 400u;

	private static readonly System.Collections.Generic.Dictionary<(ushort Kind, ulong Key), ulong> Last = new System.Collections.Generic.Dictionary<(ushort, ulong), ulong>();

	private static readonly System.Collections.Generic.Dictionary<ulong, EnemyVoice> Voices = new System.Collections.Generic.Dictionary<ulong, EnemyVoice>();

	private static readonly System.Collections.Generic.Dictionary<int, uint> LastHurtVoice = new System.Collections.Generic.Dictionary<int, uint>();

	private static readonly System.Collections.Generic.Dictionary<(ushort Kind, ulong Key), Vector3> Touched = new System.Collections.Generic.Dictionary<(ushort, ulong), Vector3>();

	private static readonly System.Collections.Generic.Dictionary<(ushort Kind, ulong Key), (ulong State, ulong Extra)> Originals = new System.Collections.Generic.Dictionary<(ushort, ulong), (ulong, ulong)>();

	private static readonly System.Collections.Generic.Dictionary<(ushort Kind, ulong Key), (ulong State, ulong Extra)> Applied = new System.Collections.Generic.Dictionary<(ushort, ulong), (ulong, ulong)>();

	private static SoundTier _tier;

	private static readonly PayloadReader EventReader = new PayloadReader(Array.Empty<byte>());

	private static readonly PayloadReader InnerReader = new PayloadReader(Array.Empty<byte>());

	private static FxHandle? _blood;

	private static FxHandle? _concrete;

	private static FxHandle? _mineBurst;

	private static FxHandle? _foamBurst;

	private static readonly System.Collections.Generic.HashSet<int> Launched = new System.Collections.Generic.HashSet<int>();

	private static readonly System.Collections.Generic.Dictionary<string, FxHandle?> DeathBursts = new System.Collections.Generic.Dictionary<string, FxHandle>();

	private static readonly FxHandle?[] Flashes = new FxHandle[4];

	private static readonly string[] FlashNames = new string[4] { "Game:AssaultRifle_MuzzleFlash_3RD", "Game:Pistol_MuzzleFlash_3RD", "Game:Shotgun_MuzzleFlash_3RD", "Game:SubMachine_MuzzleFlash_3RD" };

	private const uint BurstGapMs = 250u;

	private static uint _foamBurstMs = uint.MaxValue;

	private static readonly uint[] _shotMs = new uint[4] { 4294967295u, 4294967295u, 4294967295u, 4294967295u };

	private static readonly ulong[] _shotItem = new ulong[4];

	private static bool _sentryPending;

	private static uint _sentryMs;

	private static Vector3 _sentryAt;

	private static readonly bool[] Down = new bool[4];

	private static readonly System.Collections.Generic.HashSet<ulong> ScanFollowed = new System.Collections.Generic.HashSet<ulong>();

	private const int HoldFrames = 3;

	private const int MatchFrames = 8;

	private static readonly System.Collections.Generic.List<(string Name, Vector3 At, int Due, uint Id)> HeldVoices = new System.Collections.Generic.List<(string, Vector3, int, uint)>();

	private const string NotRestored = "level objects could not be put into their recorded state after a jump";

	private static bool _jumping;

	private static readonly System.Collections.Generic.List<uint> Caught = new System.Collections.Generic.List<uint>();

	internal static WorldStateSetter? Setter { get; set; }

	internal static void Present(Record r, WorldState state, float speed)
	{
		_tier = PlaybackClock.Tier(speed);
		PayloadReader payloadReader = EventReader.On(r.Payload);
		try
		{
			if (_sentryPending)
			{
				SentryAfter(r);
			}
			switch (r.EventType)
			{
			case 11:
				Shot(payloadReader, state, r.TimeMs);
				break;
			case 101:
				ReplayEvents.Noted(new ReplayNote(r.TimeMs, payloadReader.Text(), payloadReader.Text(), payloadReader.Text(), payloadReader.U() != 0));
				break;
			case 4:
				Puppeteer.EnemyLimb((int)payloadReader.U(), payloadReader.U());
				break;
			case 33:
			{
				payloadReader.U();
				(float X, float Y, float Z) tuple8 = payloadReader.Pos();
				float item7 = tuple8.X;
				float item8 = tuple8.Y;
				float item9 = tuple8.Z;
				ulong num13 = payloadReader.U();
				(float X, float Y, float Z) tuple9 = payloadReader.Pos();
				float item10 = tuple9.X;
				float item11 = tuple9.Y;
				float item12 = tuple9.Z;
				ulong audioId = payloadReader.U();
				int fireMode = (int)payloadReader.U();
				if (Deployables.Shot(num13, new Vector3(item7, item8, item9), new Vector3(item10, item11, item12), ref audioId, ref fireMode, out var muzzle))
				{
					if (_tier == SoundTier.All && audioId != 0L)
					{
						Il2CppSystem.Collections.Generic.List<string> list = Deployables.FireSound(num13, (uint)audioId, fireMode, r.TimeMs);
						if (list != null)
						{
							Il2CppSystem.Collections.Generic.List<string>.Enumerator enumerator = list.GetEnumerator();
							while (enumerator.MoveNext())
							{
								Post(enumerator.Current, muzzle);
							}
						}
					}
					ref FxHandle reference2 = ref Flashes[0];
					FxHandle fxHandle = reference2 ?? (reference2 = Fx.Find(FlashNames[0]));
					if (fxHandle != null)
					{
						Fx.Play(fxHandle, muzzle, new Vector3(item10, item11, item12));
					}
				}
				else
				{
					_sentryPending = true;
					_sentryMs = r.TimeMs;
					_sentryAt = new Vector3(item7, item8, item9);
				}
				break;
			}
			case 39:
			{
				int entity5 = (int)payloadReader.U();
				bool flag3 = payloadReader.U() == 1;
				Puppeteer.EnemyFeelers(entity5, flag3);
				if (Where(state, entity5, out var at8))
				{
					Sound(flag3 ? "SCOUT_FEELERS_OUT" : "SCOUT_FEELERS_IN", at8, key: false);
				}
				break;
			}
			case 26:
				if (Setter != null && Setter.Spawns(state.ItemSpawns, state.ItemSpawns.Count) > 0)
				{
					Skipped.Note("an item spawned during the recorded level could not be shown", "after a jump");
				}
				break;
			case 10:
				Downed(payloadReader);
				break;
			case 12:
			{
				int entity6 = (int)payloadReader.U() & 3;
				ulong num11 = payloadReader.U();
				payloadReader.U();
				if (Where(state, entity6, out var at9))
				{
					Sound(num11 switch
					{
						1uL => "MELEE_SWISH_HEAVY",
						2uL => "MELEE_SHOVE",
						_ => "MELEE_SWISH_REGULAR",
					}, at9, key: false);
				}
				break;
			}
			case 3:
			{
				EnemyHurtEvent enemyHurtEvent = EnemyHurtEvent.Read(payloadReader);
				int entity = enemyHurtEvent.Entity;
				long num2 = enemyHurtEvent.Kind;
				float damage = enemyHurtEvent.Damage;
				bool settled = enemyHurtEvent.Settled;
				float taken = enemyHurtEvent.Taken;
				bool weak = enemyHurtEvent.Weak;
				bool behind = enemyHurtEvent.Behind;
				bool weak2 = weak;
				float num3 = taken;
				bool flag = settled;
				float num4 = damage;
				ulong num5 = (ulong)num2;
				int num6 = entity;
				Vector3 point;
				bool flag2 = Puppeteer.LimbPoint(num6, enemyHurtEvent.LimbId, out point);
				if (Where(state, num6, out var at))
				{
					if (num5 == 0L)
					{
						Vector3 at2 = (flag2 ? point : at);
						Sound("BULLETHITENEMYSYNC", at2, key: false);
						Impact(ref _blood, "Game:FX_3D_Blood_Impact", at2, Vec.Up);
					}
					if (speed <= 2f)
					{
						ReplayScreen.DamagePop(flag2 ? point : (at + Vec.Up), flag ? num3 : num4, weak2, behind);
					}
					if (!LastHurtVoice.TryGetValue(num6, out var value) || r.TimeMs - value >= 400)
					{
						LastHurtVoice[num6] = r.TimeMs;
						HoldSound(VoiceOf(state, num6).Hurt, at);
					}
				}
				break;
			}
			case 2:
			{
				int num12 = (int)payloadReader.U();
				if (payloadReader.U() == 1 && (uint)num12 < 4096u && state.Poses[num12].Present)
				{
					ref Pose reference = ref state.Poses[num12];
					Vector3 at10 = new Vector3(reference.X, reference.Y, reference.Z);
					EnemyVoice enemyVoice2 = VoiceOf(state, num12);
					Sound(enemyVoice2.Death, at10, key: true);
					Burst(enemyVoice2.DeathFx, at10);
				}
				LastHurtVoice.Remove(num12);
				break;
			}
			case 64:
				if (_tier == SoundTier.All)
				{
					SaidLine saidLine = ReplayExtras.Said(r.Payload);
					if (saidLine.Slot >= 0)
					{
						Puppeteer.StandInOf(saidLine.Slot)?.Say(saidLine.Slot, saidLine.Event);
					}
				}
				break;
			case 70:
				var (entity3, strength, x3, y3, z3) = ReplayExtras.Beat(r.Payload);
				Puppeteer.EnemyBeat(entity3, strength, new Vector3(x3, y3, z3));
				break;
			case 53:
			{
				int entity2 = (int)payloadReader.U();
				if (Where(state, entity2, out var at4))
				{
					HoldSound(VoiceOf(state, entity2).Scream, at4);
				}
				break;
			}
			case 36:
			{
				int num8 = (int)payloadReader.U();
				ulong num9 = payloadReader.U();
				(float X, float Y, float Z) tuple4 = payloadReader.Pos();
				float item4 = tuple4.X;
				float item5 = tuple4.Y;
				float item6 = tuple4.Z;
				Vector3 at5 = new Vector3(item4, item5, item6);
				payloadReader.U();
				EnemyVoice enemyVoice = VoiceOf(state, num8);
				switch (num9)
				{
				case 2uL:
					if (Puppeteer.EnemyTongue(num8, (int)payloadReader.U(), at5))
					{
						Launched.Add(num8);
					}
					if (enemyVoice.TongueOut.Length > 0)
					{
						HoldSound(enemyVoice.TongueOut, at5);
					}
					break;
				case 0uL:
					if (!Launched.Contains(num8))
					{
						Puppeteer.EnemyTongue(num8, 0, at5);
						if (enemyVoice.TongueOut.Length > 0)
						{
							HoldSound(enemyVoice.TongueOut, at5);
						}
					}
					break;
				default:
					Launched.Remove(num8);
					if (enemyVoice.TongueBack.Length > 0)
					{
						HoldSound(enemyVoice.TongueBack, at5);
					}
					break;
				}
				break;
			}
			case 37:
			{
				ulong num = payloadReader.U();
				ulong id = payloadReader.U();
				var (x, y, z) = payloadReader.Pos();
				switch (num)
				{
				case 0uL:
					Flights.Fired(ReplayExtras.AimedProjectile(r.Payload).Type);
					Sound("SHOOTERFIREMEDIUMPROJECTILE", new Vector3(x, y, z), key: false);
					break;
				case 1uL:
					FoamLaunch(r.TimeMs, new Vector3(x, y, z));
					break;
				case 3uL:
				{
					ulong type = payloadReader.U();
					var (x2, y2, z2) = payloadReader.Pos();
					Flights.Sample(id, r.TimeMs, new Vector3(x, y, z), type, new Vector3(x2, y2, z2));
					break;
				}
				case 4uL:
					Flights.Ended(id);
					break;
				}
				break;
			}
			case 23:
				if (payloadReader.U() == 1 && Camera.main != null)
				{
					Sound("PLAY_WAVE_DISTANT_ROAR", Camera.main.transform.position, key: true);
				}
				break;
			case 24:
				payloadReader.U();
				var (x6, y6, z6) = payloadReader.Pos();
				Sound("TERMINAL_INPUT_3RD_PERSON", new Vector3(x6, y6, z6), key: false);
				break;
			case 73:
			case 74:
			case 75:
				Terminals.Present(r, _tier == SoundTier.All);
				break;
			case 13:
			{
				if (Where(state, (int)payloadReader.U() & 3, out var at11))
				{
					Sound("PLAYERHURTGENERIC", at11, key: false);
				}
				break;
			}
			case 49:
			{
				int entity8 = (int)payloadReader.U();
				ES_StateEnum state2 = (ES_StateEnum)payloadReader.U();
				int animation = (int)payloadReader.U();
				var (x5, y5, z5) = payloadReader.Pos();
				Puppeteer.EnemyAttack(entity8, state2, new Vector3(x5, y5, z5), animation, (float)payloadReader.U() / 1000f);
				break;
			}
			case 50:
			{
				int entity7 = (int)payloadReader.U();
				ES_HitreactType type2 = (ES_HitreactType)payloadReader.U();
				ImpactDirection direction = (ImpactDirection)payloadReader.U();
				Puppeteer.EnemyHit(entity7, type2, direction, (int)payloadReader.U());
				break;
			}
			case 38:
			{
				int entity4 = (int)payloadReader.U();
				ulong num10 = payloadReader.U();
				if (num10 == 0L)
				{
					Puppeteer.EnemyScream(entity4, (int)payloadReader.U());
				}
				if (Where(state, entity4, out var at7))
				{
					Sound((num10 == 0L) ? VoiceOf(state, entity4).Scream : "SCOUT_DETECT_SCREAM", at7, key: false);
				}
				break;
			}
			case 14:
			{
				if (Where(state, (int)payloadReader.U() & 3, out var at6))
				{
					Sound("REVIVEEND", at6, key: false);
				}
				break;
			}
			case 41:
				payloadReader.U();
				var (x4, y4, z4) = payloadReader.Pos();
				Sound("PING_PLACED_GENERIC", new Vector3(x4, y4, z4), key: false);
				break;
			case 95:
			case 96:
			case 98:
			case 99:
			case 102:
			case 103:
			case 114:
			case 115:
				ShownPlayback.Present(r.EventType, r.Payload, state, _tier, r.TimeMs);
				break;
			case 35:
			{
				ulong num7 = payloadReader.U();
				(float X, float Y, float Z) tuple3 = payloadReader.Pos();
				float item = tuple3.X;
				float item2 = tuple3.Y;
				float item3 = tuple3.Z;
				Vector3 at3 = new Vector3(item, item2, item3);
				Deployables.Exploded(at3);
				if (num7 == 1)
				{
					Sound("GLUE_MINE_EXPLODE", at3, key: false);
				}
				if (num7 == 1)
				{
					Impact(ref _foamBurst, "Game:FX_TripmineGlue", at3, Vec.Up);
				}
				else
				{
					Impact(ref _mineBurst, "Game:FX_Tripmine", at3, Vec.Up);
				}
				break;
			}
			default:
				if (Timeline.IsStateEvent(r.EventType) || LevelPiece(r.EventType))
				{
					StateChanged(r.EventType, payloadReader, r.TimeMs);
				}
				break;
			}
		}
		catch (Exception ex)
		{
			Skipped.Note("event " + r.EventType + " could not be presented", ex.Message);
		}
	}

	private static void Burst(string name, Vector3 at)
	{
		if (!DeathBursts.TryGetValue(name, out FxHandle value))
		{
			value = (DeathBursts[name] = Fx.Find(name));
		}
		if (value != null)
		{
			Fx.Play(value, at, Vec.Up);
		}
	}

	private static Vector3 MuzzleFlash(int slot, ulong flash, Vector3 origin, Vector3 end)
	{
		StandIn standIn = Puppeteer.StandInOf(slot);
		if (standIn != null && standIn.Visible && standIn.MuzzleFlash(out var muzzle))
		{
			return muzzle;
		}
		int num = (int)Math.Min(flash, 3uL);
		ref FxHandle reference = ref Flashes[num];
		FxHandle fxHandle = reference ?? (reference = Fx.Find(FlashNames[num]));
		if (fxHandle != null)
		{
			Fx.Play(fxHandle, origin, end - origin);
		}
		return origin;
	}

	private static void Impact(ref FxHandle? cache, string name, Vector3 at, Vector3 normal)
	{
		if (cache == null)
		{
			cache = Fx.Find(name);
		}
		if (cache != null)
		{
			Fx.Play(cache, at, normal);
		}
	}

	private static void Shot(PayloadReader read, WorldState state, uint timeMs)
	{
		ulong num = read.U();
		ulong num2 = read.U();
		(float X, float Y, float Z) tuple = read.Pos();
		float item = tuple.X;
		float item2 = tuple.Y;
		float item3 = tuple.Z;
		(float X, float Y, float Z) tuple2 = read.Pos();
		float item4 = tuple2.X;
		float item5 = tuple2.Y;
		float item6 = tuple2.Z;
		bool flag = read.U() == 1;
		ulong num3 = read.U();
		Vector3 vector = new Vector3(item, item2, item3);
		Vector3 vector2 = new Vector3(item4, item5, item6);
		int num4 = (int)num & 3;
		ulong flash = 0uL;
		if (state.Objects.TryGetValue((Kind: (ushort)48, Key: num2), out byte[] value))
		{
			PayloadReader payloadReader = InnerReader.On(value);
			payloadReader.U();
			payloadReader.Text();
			flash = payloadReader.U();
		}
		if (!FirstPerson.Muzzle(num4, out var muzzle))
		{
			muzzle = MuzzleFlash(num4, flash, vector, vector2);
		}
		Fx.Tracer(muzzle, vector2);
		if (num3 == 2)
		{
			Impact(ref _blood, "Game:FX_3D_Blood_Impact", vector2, vector - vector2);
		}
		bool flag2 = _shotMs[num4] != timeMs || _shotItem[num4] != num2;
		_shotMs[num4] = timeMs;
		_shotItem[num4] = num2;
		if (flag2 && state.Objects.TryGetValue((Kind: (ushort)48, Key: num2), out byte[] value2))
		{
			PayloadReader payloadReader2 = InnerReader.On(value2);
			payloadReader2.U();
			string text = payloadReader2.Text();
			Il2CppSystem.Collections.Generic.List<string> list = Deployables.ShotList(text);
			if (list != null)
			{
				Il2CppSystem.Collections.Generic.List<string>.Enumerator enumerator = list.GetEnumerator();
				while (enumerator.MoveNext())
				{
					Sound(enumerator.Current, muzzle, key: false);
				}
			}
			else if (text.Length > 0)
			{
				Sound(text, muzzle, key: false);
			}
		}
		if (num3 == 1)
		{
			Impact(ref _concrete, "Game:FX_BulletImpact_Concrete", vector2, vector - vector2);
		}
		if (flag2 && (num3 == 1 || (num3 == 0 && flag)))
		{
			Sound("BULLETHITCONCRETESYNC", vector2, key: false);
		}
	}

	private static void FoamLaunch(uint timeMs, Vector3 at)
	{
		System.Collections.Generic.List<uint> list = Replayer.Report?.FoamLaunches;
		if (timeMs == _foamBurstMs)
		{
			return;
		}
		if (list == null || list.BinarySearch(timeMs) < 0)
		{
			if (_foamBurstMs == uint.MaxValue || timeMs <= _foamBurstMs || timeMs - _foamBurstMs > 250)
			{
				_foamBurstMs = timeMs;
				Sound("GLUEGUNFIRE1SHOT", at, key: true);
			}
			return;
		}
		int num = list.BinarySearch(timeMs);
		while (num > 0 && list[num - 1] == timeMs)
		{
			num--;
		}
		if (num <= 0 || timeMs - list[num - 1] > 250)
		{
			_foamBurstMs = timeMs;
			int num2 = 1;
			for (int i = num + 1; i < list.Count && list[i] - list[i - 1] <= 250; i++)
			{
				num2++;
			}
			if (_tier != SoundTier.Mute && (num2 <= 1 || !ReplaySounds.Post("GLUEGUN_BURST_" + Math.Clamp(num2, 5, 12).ToString("00"), at)))
			{
				ReplaySounds.Post("GLUEGUNFIRE1SHOT", at);
			}
		}
	}

	private static void SentryAfter(Record next)
	{
		_sentryPending = false;
		if (next.EventType == 3 && next.TimeMs == _sentryMs)
		{
			PayloadReader payloadReader = InnerReader.On(next.Payload);
			int entity = (int)payloadReader.U();
			ulong num = payloadReader.U();
			payloadReader.U();
			payloadReader.U();
			if (num == 0L && Puppeteer.LimbPoint(entity, payloadReader.U(), out var point))
			{
				SentryShow(point);
				return;
			}
		}
		SentryShow(null);
	}

	private static void SentryShow(Vector3? hit)
	{
		ref FxHandle reference = ref Flashes[0];
		FxHandle fxHandle = reference ?? (reference = Fx.Find(FlashNames[0]));
		if (fxHandle != null)
		{
			Vector3 sentryAt = _sentryAt;
			Vector3 direction;
			if (hit.HasValue)
			{
				Vector3 valueOrDefault = hit.GetValueOrDefault();
				direction = valueOrDefault - _sentryAt;
			}
			else
			{
				direction = Vec.Zero;
			}
			Fx.Play(fxHandle, sentryAt, direction);
		}
		if (hit.HasValue)
		{
			Vector3 valueOrDefault2 = hit.GetValueOrDefault();
			Fx.Tracer(_sentryAt, valueOrDefault2);
		}
	}

	private static void Downed(PayloadReader read)
	{
		int num = (int)read.U() & 3;
		for (int i = 0; i < 6; i++)
		{
			read.U();
		}
		bool flag = read.U() == 1;
		if (flag != Down[num])
		{
			Down[num] = flag;
			if (flag && num == Replayer.Follow && ReplayCamera.Mode == ViewMode.Eye && Camera.main != null)
			{
				Sound("PLAYER_DOWNED_1ST_PERSON", Camera.main.transform.position, key: true);
			}
		}
	}

	private static void DownedAt(WorldState state)
	{
		for (int i = 0; i < 4; i++)
		{
			Down[i] = false;
			byte[] array = state.PlayerStatus[i];
			if (array != null)
			{
				PayloadReader payloadReader = InnerReader.On(array);
				for (int j = 0; j < 7; j++)
				{
					payloadReader.U();
				}
				Down[i] = payloadReader.U() == 1;
			}
		}
	}

	private static void StateChanged(ushort kind, PayloadReader read, uint timeMs)
	{
		ulong num = read.U();
		ulong num2 = read.U();
		ulong num3 = read.U();
		(float X, float Y, float Z) tuple = read.Pos();
		float item = tuple.X;
		float item2 = tuple.Y;
		float item3 = tuple.Z;
		ulong num4 = Seen(kind, num2, num3);
		ulong value;
		bool flag = Last.TryGetValue((kind, num), out value);
		if (flag && value == num4)
		{
			return;
		}
		Last[(kind, num)] = num4;
		Vector3 vector = new Vector3(item, item2, item3);
		if (Settable(kind))
		{
			Touch(kind, num, vector);
		}
		ItemHome(kind, num, read);
		switch (kind)
		{
		case 20:
			Show(kind, num, vector, num2, num3, key: true);
			break;
		case 25:
		case 42:
		case 59:
		case 76:
			Show(kind, num, vector, num2, num3, key: false);
			break;
		case 77:
		case 78:
		case 79:
			Show(kind, num, vector, num2, num3, key: true);
			break;
		case 80:
		case 81:
		case 84:
		case 85:
			Show(kind, num, vector, num2, num3, key: false);
			break;
		case 82:
			if (!flag || (value & 0xFF) != num2)
			{
				Show(kind, num, vector, num2, num3, key: true);
			}
			break;
		case 27:
			if (Setter != null && !Put(kind, num, vector, num2, num3, instant: true))
			{
				string text = num.ToString();
				Vector3 vector2 = vector;
				Skipped.Note("a recorded item has no item in the replay level", "key " + text + " near " + vector2.ToString());
			}
			break;
		case 22:
			Put(kind, num, vector, num2, num3, instant: true);
			break;
		case 21:
		{
			bool flag2 = !flag || (value & 0xFF) != num2;
			if (flag2)
			{
				Put(kind, num, vector, num2, num3, instant: true);
			}
			if (num2 == 4 && flag2)
			{
				Sound("BIOSCAN_PROGRESS_COUNTER_COMPLETE", vector, key: true);
			}
			bool flag3 = ((num3 >> 8 + (Replayer.Follow & 3)) & 1) == 1 && num2 == 3;
			if (flag3 != ScanFollowed.Contains(num))
			{
				if (flag3)
				{
					ScanFollowed.Add(num);
					Sound("BIOSCAN_ENTER", vector, key: true);
				}
				else
				{
					ScanFollowed.Remove(num);
					Sound("BIOSCAN_EXIT", vector, key: true);
				}
			}
			break;
		}
		case 34:
			if (num2 == 1)
			{
				Sound("STICKYMINETRIGGER", vector, key: false);
			}
			Deployables.Note(kind, num, num2, num3, vector, read, live: true);
			break;
		case 32:
			if (num2 == 0L)
			{
				HoldSound("SENTRYGUN_DEPLOY", vector);
			}
			Deployables.Note(kind, num, num2, num3, vector, read, live: true);
			break;
		case 61:
			Deployables.Note(kind, num, num2, num3, vector, read, live: true);
			if (num2 == 0L)
			{
				FoamLaunch(timeMs, vector);
			}
			break;
		case 60:
			Put(kind, num, vector, num2, num3, instant: true);
			break;
		case 43:
			Put(kind, num, vector, num2, num3, instant: true);
			switch (num2)
			{
			case 2uL:
				Sound("REACTOR_STARTUP", vector, key: false);
				break;
			case 6uL:
				Sound("REACTOR_SHUTDOWN", vector, key: false);
				break;
			}
			break;
		case 44:
			EnvironmentView.Recorded((uint)num2);
			break;
		}
	}

	private static void Show(ushort kind, ulong objectKey, Vector3 at, ulong value, ulong extra, bool key)
	{
		bool flag = _tier == SoundTier.All || (_tier == SoundTier.KeyOnly && key);
		if (Setter != null && !Put(kind, objectKey, at, value, extra, !flag))
		{
			string text = kind.ToString();
			Vector3 vector = at;
			Skipped.Note("a level object has no object of its kind near its recorded place", "kind " + text + " near " + vector.ToString());
		}
	}

	private static EnemyVoice VoiceOf(WorldState state, int entity)
	{
		if (!state.Enemies.TryGetValue(entity, out (ulong, ulong, float) value))
		{
			return EnemyVoice.Of(null);
		}
		if (!Voices.TryGetValue(value.Item1, out var value2))
		{
			value2 = (Voices[value.Item1] = EnemyVoice.Of(GameDataBlockBase<EnemyDataBlock>.GetBlock((uint)value.Item1)?.name));
		}
		return value2;
	}

	private static bool Settable(ushort kind)
	{
		bool flag;
		switch (kind)
		{
		case 20:
		case 21:
		case 22:
		case 25:
		case 27:
		case 42:
		case 43:
		case 59:
		case 60:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return LevelPiece(kind);
		}
		return true;
	}

	private static bool LevelPiece(ushort kind)
	{
		if ((kind != 76 && kind != 82) || 1 == 0)
		{
			return Machine(kind);
		}
		return true;
	}

	private static bool Machine(ushort kind)
	{
		if ((uint)(kind - 77) <= 4u || (uint)(kind - 84) <= 1u)
		{
			return true;
		}
		return false;
	}

	private static ulong Seen(ushort kind, ulong value, ulong extra)
	{
		bool flag;
		switch (kind)
		{
		case 21:
		case 61:
		case 76:
		case 82:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			if (!Machine(kind))
			{
				return value;
			}
			return value | (extra << 16);
		}
		return value | (extra << 8);
	}

	private static void ItemHome(ushort kind, ulong key, PayloadReader read)
	{
		if (kind != 27 || Setter == null)
		{
			return;
		}
		for (int i = 0; i < 4; i++)
		{
			if (read.AtEnd)
			{
				return;
			}
			read.U();
		}
		if (!read.AtEnd)
		{
			var (x, y, z) = read.Pos();
			Setter.Home(key, new Vector3(x, y, z));
		}
	}

	private static void Touch(ushort kind, ulong key, Vector3 at)
	{
		if (!Touched.ContainsKey((kind, key)) && Setter != null && Setter.Original(kind, at, out var state, out var extra))
		{
			Originals[(kind, key)] = (state, extra);
		}
		Touched[(kind, key)] = at;
	}

	private static bool Where(WorldState state, int entity, out Vector3 at)
	{
		float x;
		float y;
		float z;
		float qx;
		float qy;
		float qz;
		float qw;
		bool result = state.Place(entity, state.Poses[entity].TimeMs, out x, out y, out z, out qx, out qy, out qz, out qw);
		at = new Vector3(x, y, z);
		return result;
	}

	private static void Sound(string name, Vector3 at, bool key)
	{
		if (_tier != SoundTier.Mute && (_tier != SoundTier.KeyOnly || key))
		{
			Post(name, at);
		}
	}

	private static void Post(string name, Vector3 at)
	{
		ReplaySounds.Post(name, at);
	}

	private static void HoldSound(string name, Vector3 at)
	{
		if (_tier != SoundTier.Mute && _tier != SoundTier.KeyOnly && AudioKit.TryGameEventId(name, out var id))
		{
			HeldVoices.Add((name, at, Time.frameCount + 3, id));
		}
	}

	internal static void Flush()
	{
		if (_sentryPending)
		{
			_sentryPending = false;
			SentryShow(null);
		}
		EnvironmentView.Frame();
		ShownPlayback.Frame();
		for (int num = HeldVoices.Count - 1; num >= 0; num--)
		{
			(string, Vector3, int, uint) tuple = HeldVoices[num];
			if (Time.frameCount >= tuple.Item3)
			{
				HeldVoices.RemoveAt(num);
				if (!GameVoices.PostedWithin(tuple.Item4, 8))
				{
					Post(tuple.Item1, tuple.Item2);
				}
			}
		}
	}

	private static ulong FirstState(ushort kind)
	{
		return kind switch
		{
			20 => 1uL,
			25 => 1uL,
			27 => 0uL,
			42 => 2uL,
			43 => 0uL,
			22 => 0uL,
			82 => 0uL,
			21 => 0uL,
			60 => 0uL,
			59 => 0uL,
			_ => 0uL,
		};
	}

	internal static void Jumped(WorldState state)
	{
		_foamBurstMs = uint.MaxValue;
		ReplaySounds.StopAll();
		ShownPlayback.Jumped(state, _tier == SoundTier.All);
		Last.Clear();
		LastHurtVoice.Clear();
		HeldVoices.Clear();
		Launched.Clear();
		Flights.Clear();
		_sentryPending = false;
		Array.Fill(_shotMs, uint.MaxValue);
		DownedAt(state);
		if (Setter != null)
		{
			Setter.Spawns(state.ItemSpawns, state.ItemSpawns.Count);
		}
		uint num = 0u;
		_jumping = true;
		try
		{
			foreach (var (tuple2, vector2) in Touched)
			{
				if (PuzzleRebuild.Owns(tuple2.Item1) || state.Objects.ContainsKey(tuple2) || state.Extras.ContainsKey(tuple2))
				{
					continue;
				}
				if (tuple2.Item1 == 27 && Setter != null && Setter.NotSpawnedYet(tuple2.Item2))
				{
					Applied.Remove(tuple2);
					continue;
				}
				ulong num2;
				ulong extra;
				if (Originals.TryGetValue(tuple2, out (ulong, ulong) value))
				{
					(num2, extra) = value;
				}
				else
				{
					ulong num3 = FirstState(tuple2.Item1);
					extra = 0uL;
					num2 = num3;
				}
				if (Holds(tuple2, num2, extra))
				{
					continue;
				}
				Vector3 vector4;
				if (tuple2.Item1 == 27)
				{
					Vector3? vector3 = Setter?.Home(tuple2.Item2);
					if (vector3.HasValue)
					{
						Vector3 valueOrDefault = vector3.GetValueOrDefault();
						vector4 = valueOrDefault;
						goto IL_01ad;
					}
				}
				vector4 = vector2;
				goto IL_01ad;
				IL_01ad:
				Vector3 at = vector4;
				if (!Put(tuple2.Item1, tuple2.Item2, at, num2, extra, instant: true))
				{
					Unrestored(tuple2.Item1, tuple2.Item2);
				}
			}
			byte[] value2;
			StateKey key2;
			ushort kind;
			ulong key3;
			foreach (System.Collections.Generic.KeyValuePair<StateKey, byte[]> extra2 in state.Extras)
			{
				extra2.Deconstruct(out var key, out value2);
				key2 = key;
				key2.Deconstruct(out kind, out key3);
				ushort kind2 = kind;
				byte[] payload = value2;
				if (LevelPiece(kind2) && !PuzzleRebuild.Owns(kind2))
				{
					num = JumpedTo(kind2, payload, num);
				}
			}
			foreach (System.Collections.Generic.KeyValuePair<StateKey, byte[]> @object in state.Objects)
			{
				@object.Deconstruct(out key2, out value2);
				StateKey key = key2;
				key.Deconstruct(out kind, out key3);
				ushort num4 = kind;
				byte[] payload2 = value2;
				if (num4 != 48 && !PuzzleRebuild.Owns(num4))
				{
					num = JumpedTo(num4, payload2, num);
				}
			}
			foreach (PuzzleRebuild.Step item in PuzzleRebuild.Steps(Touched.Keys, state))
			{
				if (item.Payload != null)
				{
					JumpedTo(item.Kind, item.Payload, num);
					continue;
				}
				if (!Put(item.Kind, item.Key, Touched[(item.Kind, item.Key)], FirstState(item.Kind), 0uL, instant: true))
				{
					Unrestored(item.Kind, item.Key);
				}
				Applied.Remove((item.Kind, item.Key));
			}
		}
		finally
		{
			_jumping = false;
		}
		EnvironmentView.Recorded(num);
		Terminals.Jumped(state);
		ScanFollowed.Clear();
		Deployables.Restore(state);
	}

	private static void Unrestored(ushort kind, ulong key)
	{
		Skipped.Note("level objects could not be put into their recorded state after a jump", "kind " + kind + " key " + key);
	}

	private static bool Holds((ushort Kind, ulong Key) id, ulong state, ulong extra)
	{
		if ((id.Kind != 27 || (byte)state != 0) && Applied.TryGetValue(id, out (ulong, ulong) value))
		{
			(ulong, ulong) tuple = value;
			if (tuple.Item1 == state)
			{
				return tuple.Item2 == extra;
			}
			return false;
		}
		return false;
	}

	private static bool Put(ushort kind, ulong key, Vector3 at, ulong value, ulong extra, bool instant)
	{
		if (Setter == null)
		{
			return false;
		}
		bool flag = _jumping;
		if (flag)
		{
			bool flag2 = ((kind == 20 || kind == 42 || (uint)(kind - 76) <= 3u) ? true : false);
			flag = flag2;
		}
		bool flag3 = flag || (instant && kind == 85);
		if (flag3)
		{
			GameVoices.Catch(Caught);
		}
		bool flag4;
		try
		{
			flag4 = Setter.Set(kind, key, at, value, extra, instant);
		}
		finally
		{
			if (flag3)
			{
				GameVoices.Catch(null);
			}
		}
		if (flag3)
		{
			foreach (uint item in Caught)
			{
				AudioKit.StopGameEvent(item);
			}
			Caught.Clear();
		}
		if (flag4)
		{
			Applied[(kind, key)] = (value, extra);
			Skipped.Resolve("level objects could not be put into their recorded state after a jump", "kind " + kind + " key " + key);
		}
		return flag4;
	}

	private static uint JumpedTo(ushort kind, byte[] payload, uint environment)
	{
		PayloadReader payloadReader = new PayloadReader(payload);
		ulong num = payloadReader.U();
		ulong num2 = payloadReader.U();
		ulong extra = payloadReader.U();
		var (x, y, z) = payloadReader.Pos();
		Last[(kind, num)] = Seen(kind, num2, extra);
		if (kind == 44)
		{
			return (uint)num2;
		}
		if (!Settable(kind))
		{
			return environment;
		}
		Vector3 at = new Vector3(x, y, z);
		Touch(kind, num, at);
		ItemHome(kind, num, payloadReader);
		if (Holds((Kind: kind, Key: num), num2, extra))
		{
			return environment;
		}
		if (!Put(kind, num, at, num2, extra, instant: true))
		{
			Unrestored(kind, num);
		}
		return environment;
	}

	internal static void Reset()
	{
		ReplaySounds.StopAll();
		ShownPlayback.Reset();
		Last.Clear();
		LastHurtVoice.Clear();
		HeldVoices.Clear();
		Touched.Clear();
		Originals.Clear();
		Applied.Clear();
		Caught.Clear();
		_jumping = false;
		Launched.Clear();
		Flights.Clear();
		_sentryPending = false;
		Array.Fill(_shotMs, uint.MaxValue);
		Array.Clear(Down);
		ScanFollowed.Clear();
		Deployables.Clear();
		EnvironmentView.Reset();
		Terminals.Reset();
	}
}
