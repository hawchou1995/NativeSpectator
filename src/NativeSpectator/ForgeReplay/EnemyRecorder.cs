using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Agents;
using Enemies;
using HawReplayFoundation;
using Il2CppInterop.Runtime.InteropTypes;
using Player;
using UnityEngine;

namespace ForgeReplay;

internal static class EnemyRecorder
{
	private static class Fields
	{
		internal static readonly int Position = NativeObjects.FieldOffset<Agent>("m_position");

		internal static readonly int Mode = NativeObjects.FieldOffset<AgentAI>("m_mode");

		internal static readonly int Health = NativeObjects.FieldOffset<Dam_SyncedDamageBase>("<Health>k__BackingField");

		internal static readonly int State = NativeObjects.FieldOffset<EnemyLocomotion>("m_currentState");

		internal static readonly int StateEnum = NativeObjects.FieldOffset<ES_Base>("m_stateEnum");

		internal static readonly int Target = NativeObjects.FieldOffset<AgentAI>("m_target");

		internal static readonly int TargetAgent = NativeObjects.FieldOffset<AgentTarget>("m_agent");
	}

	internal const int FirstEntity = 4;

	internal const int MaxSlots = 1024;

	private const uint HuntingIntervalMs = 50u;

	private const uint AwakeIntervalMs = 100u;

	private const uint SleepingIntervalMs = 1000u;

	private static readonly EnemyAgent?[] Agents = new EnemyAgent[1024];

	private static readonly IntPtr[] Pointers = new IntPtr[1024];

	private static readonly int[] Generations = new int[1024];

	private static readonly int[] LocomotionStates = new int[1024];

	private static readonly Transform?[] Transforms = new Transform[1024];

	private static readonly Dam_EnemyDamageBase?[] Damages = new Dam_EnemyDamageBase[1024];

	private static readonly EnemyLocomotion?[] Locomotions = new EnemyLocomotion[1024];

	private static readonly IntPtr[] TransformAt = new IntPtr[1024];

	private static readonly IntPtr[] DamageAt = new IntPtr[1024];

	private static readonly IntPtr[] LocomotionAt = new IntPtr[1024];

	private static readonly IntPtr[] MindAt = new IntPtr[1024];

	private static bool _engineCalls;

	private static readonly Dictionary<IntPtr, int> EntityOf = new Dictionary<IntPtr, int>();

	private static readonly ulong[] DataIds = new ulong[1024];

	private static readonly ulong[] HealthTenths = new ulong[1024];

	private static readonly ulong[] SizeMilli = new ulong[1024];

	private static readonly int[] Dimensions = new int[1024];

	private static readonly int[] Seeds = new int[1024];

	private static readonly float[] MaxHealth = new float[1024];

	private static readonly uint[] NextMs = new uint[1024];

	private static readonly uint[] HotUntil = new uint[1024];

	private const uint HotMs = 2000u;

	private static int _high;

	private static int _trackedVersion = -1;

	private static readonly long[] LastMind = new long[1024];

	private static readonly int[] LastMode = new int[1024];

	private static readonly EnemyAI?[] Minds = new EnemyAI[1024];

	private const int MindsPerTick = 24;

	private static int _mindCursor;

	private static readonly HashSet<IntPtr> Died = new HashSet<IntPtr>();

	private const uint GoneKeepMs = 3000u;

	private static readonly Dictionary<ushort, int> EntityOfKey = new Dictionary<ushort, int>();

	private static readonly ushort[] Keys = new ushort[1024];

	private static readonly Dictionary<ushort, (int Entity, uint At)> GoneKeys = new Dictionary<ushort, (int, uint)>();

	private static float ReadFloat(IntPtr at, int offset)
	{
		return BitConverter.Int32BitsToSingle(Marshal.ReadInt32(at, offset));
	}

	private static int LocomotionState(int slot)
	{
		IntPtr intPtr = LocomotionAt[slot];
		IntPtr intPtr2 = ((intPtr == IntPtr.Zero) ? IntPtr.Zero : Marshal.ReadIntPtr(intPtr, Fields.State));
		if (!(intPtr2 == IntPtr.Zero))
		{
			return Marshal.ReadByte(intPtr2, Fields.StateEnum);
		}
		return 0;
	}

	private static AgentMode ModeAt(IntPtr mind)
	{
		return (AgentMode)Marshal.ReadByte(mind, Fields.Mode);
	}

	private static IntPtr PointerOf(Il2CppObjectBase? o)
	{
		return o?.Pointer ?? IntPtr.Zero;
	}

	private static EnemyAI? MindOf(int slot, EnemyAgent agent)
	{
		EnemyAI enemyAI = Minds[slot];
		if ((object)enemyAI != null)
		{
			return enemyAI;
		}
		enemyAI = (Minds[slot] = agent.AI);
		MindAt[slot] = PointerOf(enemyAI);
		return enemyAI;
	}

	internal static void NoteDead(EnemyAgent enemy)
	{
		if (Rec.On && enemy != null && !enemy.WasCollected && EntityOf.ContainsKey(enemy.Pointer))
		{
			Died.Add(enemy.Pointer);
		}
	}

	internal static int EntityOfGlobal(ushort key)
	{
		if (EntityOfKey.TryGetValue(key, out var value))
		{
			return value;
		}
		if (!GoneKeys.TryGetValue(key, out (int, uint) value2) || PlayerRecorder.Now - value2.Item2 > 3000)
		{
			return -1;
		}
		return value2.Item1;
	}

	internal static bool KeyOf(int entity, out ushort key)
	{
		int num = entity - 4;
		key = (ushort)(((uint)num < 1024u) ? Keys[num] : 0);
		if ((uint)num < 1024u)
		{
			return Agents[num] != null;
		}
		return false;
	}

	internal static void Reset()
	{
		EntityOfKey.Clear();
		GoneKeys.Clear();
		Died.Clear();
		Array.Clear(Agents);
		Array.Clear(Transforms);
		Array.Clear(Damages);
		Array.Clear(Locomotions);
		Array.Clear(Pointers);
		Array.Clear(Generations);
		Array.Fill(LocomotionStates, -1);
		EntityOf.Clear();
		Array.Clear(Minds);
		Array.Fill(LastMind, -1L);
		_mindCursor = 0;
		Array.Clear(TransformAt);
		Array.Clear(DamageAt);
		Array.Clear(LocomotionAt);
		Array.Clear(MindAt);
		Array.Clear(NextMs);
		Array.Clear(HotUntil);
		_high = 0;
		_trackedVersion = -1;
		_engineCalls = EngineCalls.Prepare(out string why);
		if (!_engineCalls)
		{
			Plugin.Logger.ErrorOnce("replay-enemy-rotation-call-missing", "The engine's rotation call is missing (" + why + "); enemy samples read rotations through the slower wrapper.");
		}
	}

	internal static void Hot(EnemyAgent? enemy)
	{
		if (enemy != null && EntityOf.TryGetValue(enemy.Pointer, out var value))
		{
			Hot(value);
		}
	}

	internal static void Hot(int entity)
	{
		int num = entity - 4;
		if ((uint)num < 1024u)
		{
			NextMs[num] = 0u;
			HotUntil[num] = PlayerRecorder.Now + 2000;
		}
	}

	private static uint IntervalOf(EnemyAlert alert, int slot, uint now)
	{
		uint num = alert switch
		{
			EnemyAlert.Hunting => 50u,
			EnemyAlert.Awake => 100u,
			_ => 1000u,
		};
		if (now < HotUntil[slot])
		{
			num = Math.Min(num, 100u);
		}
		return num + (uint)(int)(slot * 37 % (num / 4 + 1));
	}

	internal static int Entity(EnemyAgent? enemy)
	{
		if (enemy == null)
		{
			return -1;
		}
		if (EntityOf.TryGetValue(enemy.Pointer, out var value))
		{
			return value;
		}
		Track(PlayerRecorder.Pipeline, PlayerRecorder.Now);
		if (!EntityOf.TryGetValue(enemy.Pointer, out value))
		{
			return -1;
		}
		return value;
	}

	internal static void Tick(BlockPipeline pipeline, uint now)
	{
		Track(pipeline, now);
		for (int i = 0; i < _high; i++)
		{
			if (now >= NextMs[i] && !NativeObjects.GoneAt(Pointers[i]))
			{
				SampleOne(pipeline, now, i, Agents[i]);
			}
		}
		ReadMinds();
		Hooks.Projectiles.Sample();
	}

	private static void ReadMinds()
	{
		int num = 0;
		try
		{
			for (int i = 0; i < _high; i++)
			{
				if (num >= 24)
				{
					break;
				}
				int num2 = _mindCursor % _high;
				_mindCursor = (num2 + 1) % _high;
				if (!NativeObjects.GoneAt(Pointers[num2]))
				{
					WriteMind(num2, Agents[num2]);
					num++;
				}
			}
		}
		catch (Exception error)
		{
			Rec.Fail("enemy-mind", error);
		}
	}

	internal static void Mind(EnemyAgent? enemy)
	{
		int num = Entity(enemy);
		if (num < 4)
		{
			return;
		}
		EnemyAgent enemyAgent = Agents[num - 4];
		if ((object)enemyAgent == null)
		{
			return;
		}
		Hot(num);
		try
		{
			WriteMind(num - 4, enemyAgent);
		}
		catch (Exception error)
		{
			Rec.Fail("enemy-mind", error);
		}
	}

	private static void WriteMind(int slot, EnemyAgent agent)
	{
		EnemyAI? enemyAI = MindOf(slot, agent);
		IntPtr intPtr = MindAt[slot];
		if ((int)(((object)enemyAI != null) ? ModeAt(intPtr) : AgentMode.Off) != LastMode[slot])
		{
			WriteLook(slot, agent);
		}
		int num = (agent.IsTagged ? 1 : 0) | (agent.IsHibernationDetecting ? 2 : 0);
		int num2 = (int)MathF.Round(Math.Clamp(Damages[slot]?.AttachedGlueRel ?? 0f, 0f, 1f) * 100f);
		long huntedSlot = HuntedSlot(enemyAI, intPtr);
		long num3 = huntedSlot | ((long)num << 8) | ((long)num2 << 16);
		if (num3 != LastMind[slot])
		{
			LastMind[slot] = num3;
			Rec.Begin().U((ulong)(4 + slot)).U((ulong)(num3 & 0xFF))
				.U((ulong)num)
				.U((ulong)num2);
			Rec.Emit(69);
		}
	}

	private static int HuntedSlot(EnemyAI? ai, IntPtr aiAt)
	{
		if ((object)ai == null)
		{
			return 0;
		}
		IntPtr intPtr = Marshal.ReadIntPtr(aiAt, Fields.Target);
		IntPtr intPtr2 = ((intPtr == IntPtr.Zero) ? IntPtr.Zero : Marshal.ReadIntPtr(intPtr, Fields.TargetAgent));
		if (intPtr2 == IntPtr.Zero)
		{
			return 0;
		}
		int num = PlayerRecorder.SlotOfAgent(intPtr2);
		if (num >= 0)
		{
			return num + 1;
		}
		PlayerAgent playerAgent = ai.Target?.m_agent?.TryCast<PlayerAgent>();
		if (!NativeObjects.Gone(playerAgent))
		{
			return playerAgent.PlayerSlotIndex + 1;
		}
		return 0;
	}

	internal static void Full(BlockPipeline pipeline, uint now)
	{
		try
		{
			for (int i = 0; i < _high; i++)
			{
				EnemyAgent enemyAgent = Agents[i];
				if (!NativeObjects.Gone(enemyAgent))
				{
					WriteSpawn(i, enemyAgent);
					LocomotionStates[i] = -1;
					LastMind[i] = -1L;
					WriteMind(i, enemyAgent);
					SampleOne(pipeline, now, i, enemyAgent);
				}
			}
		}
		catch (Exception error)
		{
			Rec.Fail("enemy-keyframe", error);
		}
	}

	private static void Track(BlockPipeline? pipeline, uint now)
	{
		if (pipeline == null || HawReplayFoundation.Enemies.Version == _trackedVersion)
		{
			return;
		}
		_trackedVersion = HawReplayFoundation.Enemies.Version;
		ReadOnlySpan<EnemyAgent> live = HawReplayFoundation.Enemies.Live;
		int num = Math.Min(live.Length, 1024);
		int num2 = Math.Max(num, _high);
		for (int i = 0; i < num2; i++)
		{
			EnemyAgent enemyAgent = ((i < num) ? live[i] : null);
			EnemyAgent enemyAgent2 = Agents[i];
			if (enemyAgent2 != null && (NativeObjects.Gone(enemyAgent) || HawReplayFoundation.Enemies.Generation(i) != Generations[i] || !Alive(enemyAgent2)))
			{
				End(pipeline, i, enemyAgent2);
			}
			if (NativeObjects.Gone(enemyAgent) || Agents[i] != null)
			{
				continue;
			}
			if (!Alive(enemyAgent))
			{
				_trackedVersion = -1;
				continue;
			}
			Died.Remove(enemyAgent.Pointer);
			Agents[i] = enemyAgent;
			Pointers[i] = enemyAgent.Pointer;
			Transforms[i] = enemyAgent.transform;
			Damages[i] = enemyAgent.Damage;
			Locomotions[i] = enemyAgent.Locomotion;
			Generations[i] = HawReplayFoundation.Enemies.Generation(i);
			LocomotionStates[i] = -1;
			Minds[i] = enemyAgent.AI;
			TransformAt[i] = PointerOf(Transforms[i]);
			DamageAt[i] = PointerOf(Damages[i]);
			LocomotionAt[i] = PointerOf(Locomotions[i]);
			MindAt[i] = PointerOf(Minds[i]);
			DataIds[i] = enemyAgent.EnemyDataID;
			Dimensions[i] = (int)enemyAgent.DimensionIndex;
			MaxHealth[i] = Damages[i]?.HealthMax ?? 0f;
			HealthTenths[i] = (ulong)Math.Max(0, (int)Math.Round(MaxHealth[i] * 10f));
			SizeMilli[i] = (ulong)Mathf.Max(0, Mathf.RoundToInt(enemyAgent.SizeMultiplier * 1000f));
			Seeds[i] = enemyAgent.Seed;
			EntityOf[enemyAgent.Pointer] = 4 + i;
			Keys[i] = enemyAgent.GlobalID;
			EntityOfKey[Keys[i]] = 4 + i;
			_high = Math.Max(_high, i + 1);
			WriteSpawn(i, enemyAgent);
			LastMind[i] = -1L;
			try
			{
				WriteMind(i, enemyAgent);
			}
			catch (Exception error)
			{
				Rec.Fail("enemy-mind", error);
			}
			SampleOne(pipeline, now, i, enemyAgent);
		}
		if (live.Length > 1024)
		{
			Plugin.Logger.ErrorOnce("replay-enemy-slots-exhausted", "More than " + 1024 + " enemy slots are in use; the rest are not recorded.");
		}
	}

	private static bool Alive(EnemyAgent agent)
	{
		if (!NativeObjects.Gone(agent))
		{
			return agent.Alive;
		}
		return false;
	}

	private static void End(BlockPipeline pipeline, int slot, EnemyAgent agent)
	{
		bool flag = Died.Remove(Pointers[slot]) || (!NativeObjects.Gone(agent) && !agent.Alive);
		Rec.Begin().U((ulong)(4 + slot)).U((ulong)(flag ? 1 : 0));
		Rec.Emit(2);
		pipeline.Forget(4 + slot);
		EntityOf.Remove(Pointers[slot]);
		ushort key = Keys[slot];
		uint now = PlayerRecorder.Now;
		if (EntityOfKey.TryGetValue(key, out var value) && value == 4 + slot)
		{
			EntityOfKey.Remove(key);
		}
		if (GoneKeys.Count > 256)
		{
			foreach (KeyValuePair<ushort, (int, uint)> goneKey in GoneKeys)
			{
				if (now - goneKey.Value.Item2 > 3000)
				{
					GoneKeys.Remove(goneKey.Key);
				}
			}
		}
		GoneKeys[key] = (4 + slot, now);
		Agents[slot] = null;
		Pointers[slot] = IntPtr.Zero;
		Transforms[slot] = null;
		Damages[slot] = null;
		Locomotions[slot] = null;
		Minds[slot] = null;
		LastMind[slot] = -1L;
		TransformAt[slot] = (DamageAt[slot] = (LocomotionAt[slot] = (MindAt[slot] = IntPtr.Zero)));
	}

	private static void WriteSpawn(int slot, EnemyAgent agent)
	{
		Vector3 position = agent.Position;
		Rec.Begin().U((ulong)(4 + slot)).U(DataIds[slot])
			.U((ulong)Dimensions[slot])
			.Pos(position.x, position.y, position.z)
			.U(HealthTenths[slot]);
		Rec.Emit(1);
		WriteLook(slot, agent);
	}

	private static void WriteLook(int slot, EnemyAgent agent)
	{
		EnemyAI enemyAI = MindOf(slot, agent);
		LastMode[slot] = (int)((!(enemyAI == null)) ? enemyAI.Mode : AgentMode.Off);
		Rec.Begin().U((ulong)(4 + slot)).U(SizeMilli[slot])
			.S(Seeds[slot])
			.U((ulong)LastMode[slot]);
		Rec.Emit(71);
	}

	private static void SampleOne(BlockPipeline pipeline, uint now, int slot, EnemyAgent agent)
	{
		IntPtr at = Pointers[slot];
		float x = ReadFloat(at, Fields.Position);
		float y = ReadFloat(at, Fields.Position + 4);
		float z = ReadFloat(at, Fields.Position + 8);
		Quaternion quaternion = (_engineCalls ? EngineCalls.Rotation(TransformAt[slot]) : Transforms[slot].rotation);
		IntPtr intPtr = DamageAt[slot];
		float num = MaxHealth[slot];
		int num2 = ((!(intPtr == IntPtr.Zero) && !(num <= 0f)) ? Math.Clamp((int)MathF.Round(31f * ReadFloat(intPtr, Fields.Health) / num), 0, 31) : 0);
		int num3 = LocomotionState(slot);
		EnemyAlert enemyAlert = (((object)MindOf(slot, agent) != null) ? HawReplayFoundation.Enemies.Alert(ModeAt(MindAt[slot]), num3) : EnemyAlert.Off);
		NextMs[slot] = now + IntervalOf(enemyAlert, slot, now);
		pipeline.Sample(now, 4 + slot, x, y, z, quaternion.x, quaternion.y, quaternion.z, quaternion.w, (byte)((uint)enemyAlert | (uint)(num2 << 2)));
		if (num3 != LocomotionStates[slot])
		{
			LocomotionStates[slot] = num3;
			Rec.Begin().U((ulong)(4 + slot)).U((ulong)num3);
			Rec.Emit(51);
		}
	}
}
