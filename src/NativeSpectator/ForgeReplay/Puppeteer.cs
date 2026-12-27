using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AIGraph;
using Agents;
using Enemies;
using HawReplayFoundation;
using GameData;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem;
using Player;
using UnityEngine;

namespace ForgeReplay;

internal static class Puppeteer
{
	private sealed class Foe
	{
		internal EnemyAgent Agent;

		internal EnemyPuppet? Puppet;

		internal Vector3 Smoothed;

		internal ulong DataId;

		internal bool Parked;

		internal ulong LimbsShown;

		internal uint WakeSeenMs = uint.MaxValue;
	}

	private const float SpawnRadius = 70f;

	private const float DropRadius = 100f;

	private const int SpawnsPerFrame = 4;

	private const uint NotWaking = uint.MaxValue;

	private static readonly Dictionary<int, Foe> Foes = new Dictionary<int, Foe>();

	private static readonly List<int> Remove = new List<int>();

	private static readonly HashSet<ulong> MissingTypes = new HashSet<ulong>();

	private static readonly Dictionary<int, StandIn> StandIns = new Dictionary<int, StandIn>();

	private static readonly int[] Wielded = new int[4] { -1, -1, -1, -1 };

	private static readonly string[] WieldLine = new string[4] { "", "", "", "" };

	private static readonly int[] MissingWield = new int[4] { -1, -1, -1, -1 };

	private const float MakeRetrySeconds = 2f;

	private static readonly float[] _retryAt = new float[4];

	private static readonly CorpseBook<EnemyAgent> Corpses = new CorpseBook<EnemyAgent>();

	private static readonly System.Action<EnemyAgent> HideCorpse = delegate(EnemyAgent body)
	{
		if (!(body == null) && !body.WasCollected)
		{
			if (body.Locomotion != null && body.Locomotion.Dead != null)
			{
				ES_Dead eS_Dead = body.Locomotion.Dead.TryCast<ES_Dead>();
				if (eS_Dead != null && eS_Dead.m_decay == null && eS_Dead.m_currentDecayCoroutine != null && CoroutineManager.Current != null)
				{
					CoroutineManager.StopCoroutine(eS_Dead.m_currentDecayCoroutine);
					eS_Dead.m_currentDecayCoroutine = null;
				}
			}
			body.Sound?.Stop();
			body.gameObject.SetActive(value: false);
		}
	};

	private static Il2CppSystem.Action? _nothing;

	private const float SpawnRetrySeconds = 2f;

	private static readonly Dictionary<int, float> SpawnRetryAt = new Dictionary<int, float>();

	private static readonly Dictionary<int, (string Why, ulong Data)> SpawnFailures = new Dictionary<int, (string, ulong)>();

	private static bool _landed;

	internal static int EnemyCount => Foes.Count;

	internal static int ParkedCount
	{
		get
		{
			int num = 0;
			foreach (Foe value in Foes.Values)
			{
				if (value.Parked)
				{
					num++;
				}
			}
			return num;
		}
	}

	internal static int PlayerCount => StandIns.Count;

	internal static int Retaken
	{
		get
		{
			int num = 0;
			foreach (Foe value in Foes.Values)
			{
				num += value.Puppet?.Retaken ?? 0;
			}
			return num;
		}
	}

	internal static IEnumerable<(int Entity, EnemyAgent Agent)> Visible()
	{
		foreach (var (item, foe2) in Foes)
		{
			if (!foe2.Parked && foe2.Puppet != null && foe2.Puppet.Held)
			{
				yield return (Entity: item, Agent: foe2.Agent);
			}
		}
	}

	internal static void EnemyEnded(int entity, bool died)
	{
		if (SpawnFailures.Remove(entity, out (string, ulong) value))
		{
			NoteUnshown(entity, value.Item1, value.Item2);
		}
		if (!Foes.TryGetValue(entity, out Foe value2))
		{
			return;
		}
		if (died)
		{
			EnemyPuppet puppet = value2.Puppet;
			if (puppet != null && puppet.Held && !value2.Parked && puppet.Die())
			{
				Corpses.Add(value2.Agent, Frame.UnscaledTime);
				goto IL_0074;
			}
		}
		Park(value2, forever: true);
		goto IL_0074;
		IL_0074:
		Foes.Remove(entity);
	}

	private static EnemyPuppet? Live(int entity)
	{
		if (Foes.TryGetValue(entity, out Foe value) && !value.Parked)
		{
			EnemyPuppet puppet = value.Puppet;
			if (puppet != null && puppet.Held)
			{
				return puppet;
			}
		}
		return null;
	}

	internal static void EnemyAttack(int entity, ES_StateEnum state, Vector3 aim, int animation, float seconds)
	{
		Live(entity)?.Attack(state, aim, animation, seconds, null);
	}

	internal static bool EnemyTongue(int entity, int index, Vector3 at)
	{
		EnemyPuppet enemyPuppet = Live(entity);
		if (enemyPuppet == null)
		{
			return false;
		}
		try
		{
			Il2CppArrayBase<MovingEnemyTentacleBase> componentsInChildren = enemyPuppet.Agent.GetComponentsInChildren<MovingEnemyTentacleBase>(includeInactive: true);
			if (componentsInChildren == null || componentsInChildren.Length == 0)
			{
				return false;
			}
			componentsInChildren[System.Math.Clamp(index, 0, componentsInChildren.Length - 1)].Attack(at, _nothing ?? (_nothing = (System.Action)delegate
			{
			}));
			return true;
		}
		catch (System.Exception ex)
		{
			Plugin.Logger.ErrorOnce("A puppet enemy could not reach out with its tongue: " + ex.Message);
			return false;
		}
	}

	internal static void EnemyHit(int entity, ES_HitreactType type, ImpactDirection direction, int animation)
	{
		Live(entity)?.Hitreact(type, direction, animation);
	}

	internal static void EnemyScream(int entity, int animation)
	{
		Live(entity)?.Scream(animation, 3f);
	}

	internal static void EnemyBeat(int entity, float strength, Vector3 sensed)
	{
		Live(entity)?.Heartbeat(strength, sensed);
	}

	internal static void EnemyFeelers(int entity, bool spread)
	{
		Live(entity)?.Feelers(spread);
	}

	internal static void EnemyLimb(int entity, ulong limb)
	{
		if (limb > 63)
		{
			Plugin.Logger.ErrorOnce("An enemy lost limb " + limb + ", above the limb ids (0 to " + 63 + ") a jump restores: it shows only while playing past it.");
		}
		if (!Foes.TryGetValue(entity, out Foe value) || value.Parked)
		{
			return;
		}
		EnemyPuppet puppet = value.Puppet;
		if (puppet != null && puppet.Held)
		{
			if (!puppet.DestroyLimb((int)System.Math.Min(limb, 2147483647uL), instant: false))
			{
				Skipped.Note("a puppet enemy has no limb to show destroyed", "data block " + value.DataId + " limb " + limb);
			}
			value.LimbsShown |= WorldState.LimbBit(limb);
		}
	}

	internal static bool LimbPoint(int entity, ulong limb, out Vector3 point)
	{
		point = default(Vector3);
		EnemyPuppet enemyPuppet = Live(entity);
		if (enemyPuppet == null)
		{
			return false;
		}
		Il2CppReferenceArray<Dam_EnemyDamageLimb> damageLimbs = enemyPuppet.Agent.Damage.DamageLimbs;
		if (damageLimbs != null && limb < (ulong)damageLimbs.Length)
		{
			Dam_EnemyDamageLimb dam_EnemyDamageLimb = damageLimbs[(int)limb];
			if ((object)dam_EnemyDamageLimb != null)
			{
				point = dam_EnemyDamageLimb.transform.position;
				return true;
			}
		}
		return false;
	}

	private static bool MatchLimbs(int entity, Foe foe, ulong lost)
	{
		if (foe.LimbsShown == lost)
		{
			return true;
		}
		if ((foe.LimbsShown & ~lost) != 0L)
		{
			Park(foe, forever: true);
			Foes.Remove(entity);
			return false;
		}
		ulong num = lost & ~foe.LimbsShown;
		for (int i = 0; i <= 63; i++)
		{
			ulong num2 = (ulong)(1L << i);
			if ((num & num2) != 0L)
			{
				if (!foe.Puppet.DestroyLimb(i, instant: true))
				{
					Skipped.Note("a puppet enemy has no limb to show destroyed", "data block " + foe.DataId + " limb " + i);
				}
				foe.LimbsShown |= num2;
			}
		}
		return true;
	}

	internal static Transform? EnemyRoot(int entity)
	{
		return Live(entity)?.Agent.transform;
	}

	internal static EnemyAgent? EnemyAgent(int entity)
	{
		return Live(entity)?.Agent;
	}

	internal static int WieldedOf(int slot)
	{
		return Wielded[slot & 3];
	}

	internal static StandIn? StandInOf(int slot)
	{
		if (!StandIns.TryGetValue(slot & 3, out StandIn value) || !value.Held)
		{
			return null;
		}
		return value;
	}

	internal static Animator? AnimatorOf(int slot)
	{
		StandIn standIn = StandInOf(slot);
		if (standIn == null || !standIn.Visible)
		{
			return null;
		}
		return standIn.Animator;
	}

	internal static GameObject? BodyOf(int slot)
	{
		return StandInOf(slot)?.Body;
	}

	internal static void Jumped()
	{
		try
		{
			Corpses.All(HideCorpse);
			_landed = true;
			foreach (Foe value in Foes.Values)
			{
				value.WakeSeenMs = uint.MaxValue;
				if (!value.Parked)
				{
					EnemyPuppet puppet = value.Puppet;
					if (puppet != null && puppet.Held)
					{
						puppet.Settle();
						puppet.Feelers(spread: false, remove: true);
						puppet.Agent.Sound?.Stop();
					}
				}
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Logger.ErrorOnce("The puppets' actions and sounds could not be stopped after a jump: " + ex.Message);
		}
	}

	internal static void Clear()
	{
		foreach (Foe value in Foes.Values)
		{
			value.Puppet?.Dispose();
		}
		Corpses.All(HideCorpse);
		foreach (StandIn value2 in StandIns.Values)
		{
			value2.Dispose();
		}
		StandIns.Clear();
		_landed = false;
		System.Array.Clear(_retryAt);
		Foes.Clear();
		MissingTypes.Clear();
		SpawnRetryAt.Clear();
		SpawnFailures.Clear();
		System.Array.Fill(Wielded, -1);
		System.Array.Fill(WieldLine, "");
		System.Array.Fill(MissingWield, -1);
	}

	internal static void CollectEnemies(HashSet<System.IntPtr> into)
	{
		foreach (Foe value in Foes.Values)
		{
			if (value.Agent != null && !value.Agent.WasCollected)
			{
				into.Add(value.Agent.Pointer);
			}
		}
	}

	internal static void Sync(WorldState state, uint nowMs, int follow, bool eyes, Vector3? view, float rate, float seconds, IReadOnlyList<PlayerEntry> recorded)
	{
		Corpses.Due(Frame.UnscaledTime, HideCorpse);
		SyncEnemies(state, nowMs, follow, view, rate, seconds);
		SyncPlayers(state, nowMs, follow, eyes, rate, recorded);
		Deployables.Frame(nowMs);
		Deployables.World(state);
	}

	private static void SyncEnemies(WorldState state, uint nowMs, int follow, Vector3? view, float rate, float seconds)
	{
		float x;
		float y;
		float z;
		float qx;
		float qy;
		float qz;
		float qw;
		bool flag = state.Place(follow, nowMs, out x, out y, out z, out qx, out qy, out qz, out qw) || view.HasValue;
		Vector3 a = view ?? new Vector3(x, y, z);
		PlayerPlace place;
		int num = (ReplayExtras.Place(state, follow, out place) ? place.Dimension : 0);
		int num2 = 0;
		Remove.Clear();
		int key;
		foreach (KeyValuePair<int, Foe> fo in Foes)
		{
			fo.Deconstruct(out key, out var value);
			int num3 = key;
			Foe foe = value;
			if (!state.Enemies.TryGetValue(num3, out (ulong, ulong, float) value2) || value2.Item1 != foe.DataId || foe.Agent == null || foe.Agent.WasCollected)
			{
				Park(foe, forever: true);
				Remove.Add(num3);
				continue;
			}
			if ((int)value2.Item2 != num)
			{
				Park(foe, forever: true);
				Remove.Add(num3);
				continue;
			}
			if (foe.Puppet == null && !foe.Parked)
			{
				foe.Puppet = Puppets.Enemy(foe.Agent, "NAinfini.ForgeReplay");
			}
			if (flag && state.Place(num3, nowMs, out var x2, out var y2, out var z2, out qw, out qz, out qy, out qx) && !(Vector3.Distance(a, new Vector3(x2, y2, z2)) <= 100f) && !foe.Parked)
			{
				Park(foe, forever: false);
			}
		}
		foreach (int item in Remove)
		{
			Foes.Remove(item);
		}
		foreach (KeyValuePair<int, (ulong, ulong, float)> enemy in state.Enemies)
		{
			enemy.Deconstruct(out key, out var value3);
			int num4 = key;
			(ulong, ulong, float) tuple = value3;
			if (!state.Shown(num4, nowMs, out var x3, out var y3, out var z3, out var qx2, out var qy2, out var qz2, out var qw2) || (int)tuple.Item2 != num)
			{
				continue;
			}
			Vector3 vector = new Vector3(x3, y3, z3);
			Quaternion rotation = new Quaternion(qx2, qy2, qz2, qw2);
			if (!Foes.TryGetValue(num4, out Foe value4))
			{
				if ((flag && Vector3.Distance(a, vector) > 70f) || num2 >= 4 || MissingTypes.Contains(tuple.Item1))
				{
					continue;
				}
				if (GameDataBlockBase<EnemyDataBlock>.GetBlock((uint)tuple.Item1) == null)
				{
					MissingTypes.Add(tuple.Item1);
					Skipped.Note("an enemy type this game does not have", "enemy data block " + tuple.Item1);
					continue;
				}
				if (SpawnRetryAt.TryGetValue(num4, out var value5) && Frame.UnscaledTime < value5)
				{
					continue;
				}
				if (!Level.HasDimension((int)tuple.Item2) || !Level.CourseNodeIn((int)tuple.Item2, vector, 2f, out AIG_CourseNode node) || node == null)
				{
					SpawnFailed(num4, "no place to stand in its dimension", tuple.Item1);
					continue;
				}
				EnemyAgent enemyAgent = EnemyAllocator.Current.SpawnEnemy((uint)tuple.Item1, node, AgentMode.Hibernate, vector, rotation);
				if (enemyAgent == null)
				{
					SpawnFailed(num4, "the game made nothing", tuple.Item1);
					continue;
				}
				num2++;
				SpawnRetryAt.Remove(num4);
				SpawnFailures.Remove(num4);
				value4 = new Foe
				{
					Agent = enemyAgent,
					DataId = tuple.Item1
				};
				Foes[num4] = value4;
				value4.Puppet = Puppets.Enemy(enemyAgent, "NAinfini.ForgeReplay");
			}
			else if (value4.Parked)
			{
				if (flag && Vector3.Distance(a, vector) > 70f)
				{
					continue;
				}
				value4.Agent.gameObject.SetActive(value: true);
				value4.Parked = false;
				Foe value = value4;
				if (value.Puppet == null)
				{
					value.Puppet = Puppets.Enemy(value4.Agent, "NAinfini.ForgeReplay");
				}
			}
			if (value4.Puppet == null || !value4.Puppet.Held || !MatchLimbs(num4, value4, state.LimbsGone[num4]))
			{
				continue;
			}
			value4.Puppet.Rate = rate;
			ES_StateEnum eS_StateEnum = (ES_StateEnum)state.EnemyLocomotion[num4];
			if (eS_StateEnum != 0)
			{
				int variant = num4;
				bool turn = false;
				if (eS_StateEnum == ES_StateEnum.HibernateWakeUp && ReplayExtras.WakeUp(state, num4, out (bool, int, uint) wake))
				{
					if (value4.WakeSeenMs == uint.MaxValue)
					{
						value4.WakeSeenMs = nowMs;
					}
					if (nowMs < value4.WakeSeenMs + wake.Item3)
					{
						eS_StateEnum = ES_StateEnum.Hibernate;
					}
					variant = wake.Item2;
					(turn, _, _) = wake;
				}
				else
				{
					value4.WakeSeenMs = uint.MaxValue;
				}
				value4.Puppet.Stance(eS_StateEnum, variant, turn);
			}
			if (ReplayExtras.Mind(state, num4, out var mind))
			{
				value4.Puppet.Detecting(mind.Detecting);
			}
			Vector3 b = Recorded.Velocity(state, num4, nowMs);
			value4.Smoothed = Vector3.Lerp(value4.Smoothed, b, 1f - Mathf.Exp((0f - seconds) / 0.12f));
			b = value4.Smoothed;
			value4.Puppet.Drive(vector, rotation, b);
		}
	}

	private static void SpawnFailed(int entity, string why, ulong dataId)
	{
		SpawnFailures[entity] = (why, dataId);
		SpawnRetryAt[entity] = Frame.UnscaledTime + 2f;
	}

	private static void NoteUnshown(int entity, string why, ulong dataId)
	{
		Skipped.Note("a recorded enemy could not be shown: " + why, "enemy data block " + dataId + " (entity " + entity + ")");
	}

	internal static void ReportUnshown()
	{
		foreach (var (entity, tuple2) in SpawnFailures)
		{
			NoteUnshown(entity, tuple2.Item1, tuple2.Item2);
		}
		SpawnFailures.Clear();
		SpawnRetryAt.Clear();
	}

	private static void Park(Foe foe, bool forever)
	{
		if (foe.Agent == null || foe.Agent.WasCollected)
		{
			return;
		}
		foe.Puppet?.Feelers(spread: false, remove: true);
		foe.Parked = true;
		foe.Agent.gameObject.SetActive(value: false);
		if (!forever)
		{
			return;
		}
		foe.Puppet?.Dispose();
		try
		{
			if (foe.Agent.Alive)
			{
				foe.Agent.Sync?.Replicator?.Despawn();
			}
		}
		catch (System.Exception ex)
		{
			Plugin.Logger.ErrorOnce("A puppet enemy could not be taken out of the level: " + ex.Message);
		}
	}

	private static void SyncPlayers(WorldState state, uint nowMs, int follow, bool eyes, float rate, IReadOnlyList<PlayerEntry> recorded)
	{
		bool landed = _landed;
		_landed = false;
		float unscaledDeltaTime = Frame.UnscaledDeltaTime;
		for (int i = 0; i < 4; i++)
		{
			if (!ReplayFeed.EverHeld(i, recorded, Recorded.Lines))
			{
				continue;
			}
			if (!StandIns.TryGetValue(i, out StandIn value))
			{
				PlayerAgent local = Players.Local;
				if ((object)local == null || Frame.UnscaledTime < _retryAt[i])
				{
					continue;
				}
				string why;
				StandIn standIn = StandIn.Make(local, Skipped.Note, out why);
				if (standIn == null)
				{
					Plugin.Logger.ErrorOnce("The body of a recorded player could not be made: " + why);
					_retryAt[i] = Frame.UnscaledTime + 2f;
					continue;
				}
				value = (StandIns[i] = standIn);
			}
			if (!value.Held)
			{
				continue;
			}
			float x = 0f;
			float y = 0f;
			float z = 0f;
			float qx = 0f;
			float qy = 0f;
			float qz = 0f;
			float qw = 1f;
			bool flag = Recorded.Holder(i).Filled && state.Poses[i].Present && state.Shown(i, nowMs, out x, out y, out z, out qx, out qy, out qz, out qw);
			value.Visible = flag && (!eyes || i != (follow & 3));
			if (!value.Visible)
			{
				continue;
			}
			string loadout = Recorded.Holder(i).Loadout;
			value.Dress(i, Recorded.OutfitOf(loadout), Recorded.LookOf(loadout));
			NoteWield(i, state);
			if (Wielded[i] > 0)
			{
				value.Hold(Wielded[i], WieldLine[i]);
			}
			StandIn standIn3 = value;
			PlayerKit playerKit = state.PlayerKits[i];
			standIn3.Lamp(playerKit.Known && playerKit.Flashlight);
			int[] recorded2 = BodyStates.Recorded;
			foreach (int layer in recorded2)
			{
				if (ReplayExtras.AnimLayer(state, i, layer, out var played))
				{
					value.Play(layer, played.State, played.StartMs, nowMs, (float)played.FadeMs / 1000f, (float)played.Weight / 10f, landed, (rate > 0f) ? unscaledDeltaTime : 0f);
				}
			}
			value.Pose(new Vector3(x, y, z), new Quaternion(qx, qy, qz, qw) * Vec.Forward, state.PlayerForward[i], state.PlayerRight[i], state.PlayerCrouch[i], state.PlayerAimPitch[i], rate, unscaledDeltaTime, landed);
		}
	}

	internal static string Inspect()
	{
		StringBuilder stringBuilder = new StringBuilder();
		int num = 0;
		Dictionary<uint, int> dictionary = new Dictionary<uint, int>();
		foreach (EnemyAgent item in UnityEngine.Object.FindObjectsOfType<EnemyAgent>())
		{
			if (!(item == null))
			{
				num++;
				dictionary[item.EnemyDataID] = dictionary.GetValueOrDefault(item.EnemyDataID) + 1;
			}
		}
		stringBuilder.Append("foes ").Append(Foes.Count).Append(" parked ")
			.Append(ParkedCount)
			.Append(" corpses ")
			.Append(Corpses.Count)
			.Append(" active agents ")
			.Append(num)
			.Append(" by type ")
			.Append(string.Join(",", dictionary.Select((KeyValuePair<uint, int> p) => p.Key + ":" + p.Value)));
		int i;
		foreach (KeyValuePair<int, Foe> fo in Foes)
		{
			fo.Deconstruct(out i, out var value);
			int value2 = i;
			Foe foe = value;
			ulong dataId = foe.DataId;
			bool flag = ((dataId == 29 || dataId == 36) ? true : false);
			if (flag && foe.Agent != null)
			{
				stringBuilder.Append("\nbig ").Append(value2).Append(" type ")
					.Append(foe.DataId)
					.Append(" parked ")
					.Append(foe.Parked)
					.Append(" at ")
					.Append(foe.Agent.Position);
			}
		}
		foreach (KeyValuePair<int, StandIn> standIn2 in StandIns)
		{
			standIn2.Deconstruct(out i, out var value3);
			int num2 = i;
			StandIn standIn = value3;
			stringBuilder.Append("\nslot ").Append(num2).Append(' ')
				.Append(Recorded.Holder(num2).Name)
				.Append(" stand-in held ")
				.Append(standIn.Held)
				.Append(" visible ")
				.Append(standIn.Visible)
				.Append(" holds ")
				.Append(standIn.HeldName);
			if (standIn.Held && standIn.Visible)
			{
				stringBuilder.Append(' ').Append(standIn.Describe());
				int[] recorded = BodyStates.Recorded;
				for (i = 0; i < recorded.Length; i++)
				{
					int num3 = recorded[i];
					int shortNameHash = standIn.Animator.GetCurrentAnimatorStateInfo(num3).shortNameHash;
					stringBuilder.Append(" L").Append(num3).Append('=')
						.Append(BodyStates.Name(shortNameHash) ?? shortNameHash.ToString());
				}
			}
		}
		return stringBuilder.ToString();
	}

	private static void NoteWield(int slot, WorldState state)
	{
		byte[] array = state.PlayerStatus[slot];
		if (array == null)
		{
			return;
		}
		PayloadReader payloadReader = PayloadReader.Over(array);
		payloadReader.U();
		payloadReader.U();
		InventorySlot inventorySlot = (InventorySlot)payloadReader.U();
		string loadout = Recorded.Holder(slot).Loadout;
		bool flag = IsGear((int)inventorySlot);
		if (flag && Recorded.GearLineOf(loadout, (int)inventorySlot).Length == 0)
		{
			if (MissingWield[slot] != (int)inventorySlot)
			{
				MissingWield[slot] = (int)inventorySlot;
				Skipped.Note("a player's gear in the hands is not in the recording; the last known gear is shown", "player " + (slot + 1) + " slot " + inventorySlot);
			}
			flag = false;
		}
		ref PlayerKit reference = ref state.PlayerKits[slot];
		uint num = (reference.Known ? (inventorySlot switch
		{
			InventorySlot.ResourcePack => reference.PackItem,
			InventorySlot.Consumable => reference.ConsumableItem,
			InventorySlot.InLevelCarry => reference.CarryItem,
			_ => 0u,
		}) : 0u);
		uint num2 = num;
		if (flag)
		{
			Wielded[slot] = (int)inventorySlot;
			WieldLine[slot] = Recorded.GearLineOf(loadout, (int)inventorySlot);
		}
		else if (num2 != 0)
		{
			Wielded[slot] = (int)inventorySlot;
			WieldLine[slot] = StandIn.ItemLine(num2);
		}
		else if (Wielded[slot] <= 0 || !IsGear(Wielded[slot]))
		{
			Wielded[slot] = FirstKnownGear(slot);
			WieldLine[slot] = Recorded.GearLineOf(loadout, Wielded[slot]);
		}
	}

	private static bool IsGear(int wield)
	{
		InventorySlot inventorySlot = (InventorySlot)wield;
		if ((uint)((int)inventorySlot - 1) <= (uint)InventorySlot.GearSpecial || inventorySlot == InventorySlot.GearMelee)
		{
			return true;
		}
		return false;
	}

	private static int FirstKnownGear(int slot)
	{
		InventorySlot[] gearSlots = Recorded.GearSlots;
		foreach (InventorySlot inventorySlot in gearSlots)
		{
			if (Recorded.GearLineOf(Recorded.Holder(slot).Loadout, (int)inventorySlot).Length > 0)
			{
				return (int)inventorySlot;
			}
		}
		return 1;
	}
}
