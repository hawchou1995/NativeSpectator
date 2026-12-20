using System;
using System.Collections.Generic;
using System.Diagnostics;
using BoosterImplants;
using ForgeCore;
#if FORGECORE_EXTERNAL
using ChunkWriter = ForgeReplay.CompatChunks.ChunkWriter;
#endif
using Gear;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using LevelGeneration;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeReplay;

internal static class PlayerRecorder
{
	private sealed class PlayerParts
	{
		internal IntPtr Agent;

		internal Dam_PlayerDamageBase? Damage;

		internal PlayerLocomotion? Locomotion;

		internal PlayerInventoryBase? Inventory;

		internal SNet_Player? Owner;

		internal PlayerBackpack? Backpack;

		internal FirstPersonItemHolder? Holder;
	}

	private const uint RemoteIntervalMs = 33u;

	private static readonly uint[] LastRemoteMs = new uint[4];

	private static readonly Stopwatch Clock = new Stopwatch();

	private static BlockPipeline? _pipeline;

	private static readonly bool[] Present = new bool[4];

	private const uint StatusIntervalMs = 100u;

	private static readonly uint[] LastStatusMs = new uint[4];

	private static readonly int[] LastStatus = new int[28];

	private const int StatusSize = 7;

	private const uint MotionIntervalMs = 50u;

	private static readonly uint[] LastMotionMs = new uint[4];

	private static readonly (long Forward, long Right, long Crouch, long Aim)[] LastMotion = new(long, long, long, long)[4];

	private const uint KitIntervalMs = 250u;

	private const uint GearIntervalMs = 2000u;

	private const uint ObjectiveIntervalMs = 500u;

	private const uint PlaceIntervalMs = 500u;

	private const uint ThrownIntervalMs = 100u;

	private static readonly uint[] LastKitMs = new uint[4];

	private static readonly uint[] LastGearMs = new uint[4];

	private static readonly uint[] LastPlaceMs = new uint[4];

	private static uint _lastThrownMs;

	private static readonly (long Clip, long Size, long Stamina)[] LastHands = new(long, long, long)[4];

	private static readonly (long Dimension, long Zone, long Layer)[] LastPlace = new(long, long, long)[4];

	private static readonly byte[]?[] LastBoosters = new byte[4][];

	private static readonly byte[]?[] LastKit = new byte[4][];

	private static readonly string?[] LastLoadout = new string[4];

	private static readonly long[] LastLoadoutKey = new long[4] { -1L, -1L, -1L, -1L };

	private static uint _lastObjectiveMs;

	private static string _poll = "";

	private static Analysis _counted = new Analysis(exact: true);

	private static readonly PayloadReader Reader = new PayloadReader();

	private static DateTime _startedUtc;

	private static RecordingHealth _health = new RecordingHealth();

	private static double _lastFrameMs = -1.0;

	private static readonly PlayerParts?[] Parts = new PlayerParts[4];

	private static uint? _captureMs;

	private static bool _settled;

	private const float AimPitchUnit = 1.2217305f;

	private static readonly sbyte[] LastAim = new sbyte[4] { -1, -1, -1, -1 };

	private const uint AimHoldMs = 40u;

	private static uint _aimChangedMs;

	private static readonly System.Collections.Generic.List<uint> Pockets = new System.Collections.Generic.List<uint>();

	internal static uint Now => (uint)(((int?)_captureMs) ?? ((int)Clock.ElapsedMilliseconds));

	internal static BlockPipeline? Pipeline => _pipeline;

	private static PlayerParts PartsOf(PlayerAgent agent, int slot)
	{
		PlayerParts playerParts = Parts[slot];
		if (playerParts != null && playerParts.Agent == agent.Pointer)
		{
			return playerParts;
		}
		return Parts[slot] = new PlayerParts
		{
			Agent = agent.Pointer,
			Damage = agent.Damage,
			Locomotion = agent.Locomotion,
			Inventory = agent.Inventory,
			Owner = agent.Owner,
			Holder = agent.FPItemHolder
		};
	}

	internal static int SlotOfAgent(IntPtr agent)
	{
		for (int i = 0; i < Parts.Length; i++)
		{
			PlayerParts playerParts = Parts[i];
			if (playerParts != null && playerParts.Agent == agent)
			{
				return i;
			}
		}
		return -1;
	}

	internal static void Count(ushort kind, ReadOnlySpan<byte> payload)
	{
		if (_pipeline != null)
		{
			bool flag;
			switch (kind)
			{
			case 1:
			case 2:
			case 3:
			case 10:
			case 11:
			case 13:
			case 14:
			case 15:
			case 30:
			case 53:
			case 55:
			case 57:
			case 104:
			case 105:
			case 106:
			case 110:
			case 112:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				_counted.Take(Now, kind, Reader.Load(payload));
			}
		}
	}

	internal static void SnapshotTotals(Span<HostTotals> into)
	{
		_counted.HostTotalsOf(into);
	}

	internal static void Start(ChunkWriter writer)
	{
		Clock.Restart();
		_health = new RecordingHealth();
		_lastFrameMs = -1.0;
		_startedUtc = DateTime.UtcNow;
		_counted = new Analysis(Session.Header?.RecorderIsHost ?? true)
		{
			TotalsOnly = true,
			RecorderSlot = (Session.Header?.RecorderSlot ?? (-1))
		};
		Array.Clear(LastKitMs);
		Array.Clear(LastGearMs);
		Array.Clear(LastKit);
		_lastObjectiveMs = 0u;
		Array.Clear(LastPlaceMs);
		_lastThrownMs = 0u;
		ForgetExtras();
		Array.Fill(LastAim, (sbyte)(-1));
		_poll = "";
		Array.Clear(LastRemoteMs);
		Array.Clear(Present);
		Array.Clear(LastStatusMs);
		Array.Fill(LastStatus, -1);
		Array.Clear(LastMotionMs);
		Array.Fill<(long, long, long, long)>(LastMotion, (long.MinValue, 0L, 0L, 0L));
		Rec.Reset();
		EnemyRecorder.Reset();
		BodyRecorder.Reset();
		_ = ForgeCore.Enemies.Live.Length;
		Array.Clear(Parts);
		_pipeline = new BlockPipeline(writer, Plugin.Logger.Error, delegate(BlockPipeline p, uint ms)
		{
			Capture(p, ms, FullState);
		}, 0u);
		ShownRecorder.Start();
		Hooks.ItemCensus();
		_settled = false;
		HostSync.RecordingStarted();
	}

	internal static void Unsettled()
	{
		_settled = false;
	}

	internal static void Stop(bool complete)
	{
		BlockPipeline pipeline = _pipeline;
		_pipeline = null;
		try
		{
			ShownRecorder.Stop();
			if (!complete || pipeline == null)
			{
				return;
			}
			uint now = Now;
			_health.LostSamples = pipeline.LostSamples;
			_health.LostEvents = pipeline.LostEvents;
			_health.HookFailures = Rec.HookFailures;
			_health.MaxQueue = pipeline.MaxQueue;
			pipeline.Finish(now, RunSummary.Of(Session.Outcome, now, new DateTimeOffset(_startedUtc).ToUnixTimeMilliseconds(), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), _counted, _health).Encode());
		}
		finally
		{
			pipeline?.Dispose();
			Clock.Stop();
			EnemyRecorder.Reset();
			Array.Clear(Parts);
			Rec.Reset();
			BodyRecorder.Reset();
		}
		if (pipeline.LostSamples + pipeline.LostEvents > 0)
		{
			Plugin.Logger.Error($"The recording lost {pipeline.LostSamples} samples and {pipeline.LostEvents} events because the writer fell behind.");
		}
	}

	internal static void Tick()
	{
		BlockPipeline pipeline = _pipeline;
		if (pipeline != null && !pipeline.Failed)
		{
			if (Checkpoint.Recalling)
			{
				_settled = false;
			}
			else if (!_settled && Checkpoint.Settled)
			{
				_settled = true;
				pipeline.KeyframeNext();
			}
			Capture(pipeline, Now, Poll);
		}
	}

	private static void Capture(BlockPipeline pipeline, uint now, Action<BlockPipeline, uint> write)
	{
		(BlockPipeline, uint?) tuple = (_pipeline, _captureMs);
		uint? captureMs = now;
		_pipeline = pipeline;
		_captureMs = captureMs;
		try
		{
			write(pipeline, now);
		}
		finally
		{
			(_pipeline, _captureMs) = tuple;
		}
	}

	private static void Poll(BlockPipeline pipeline, uint now)
	{
		double totalMilliseconds = Clock.Elapsed.TotalMilliseconds;
		if (_lastFrameMs >= 0.0)
		{
			_health.Frame(now, totalMilliseconds - _lastFrameMs);
		}
		_lastFrameMs = totalMilliseconds;
		Hooks.Melee.Settle();
		Il2CppSystem.Collections.Generic.List<PlayerAgent> playerAgentsInLevel = PlayerManager.PlayerAgentsInLevel;
		int num = 0;
		for (int i = 0; i < playerAgentsInLevel.Count; i++)
		{
			PlayerAgent playerAgent = playerAgentsInLevel[i];
			if (playerAgent == null)
			{
				continue;
			}
			int playerSlotIndex = playerAgent.PlayerSlotIndex;
			if ((uint)playerSlotIndex >= 4u)
			{
				continue;
			}
			num |= 1 << playerSlotIndex;
			Present[playerSlotIndex] = true;
			bool isLocallyOwned = playerAgent.IsLocallyOwned;
			try
			{
				bool flag = now - LastStatusMs[playerSlotIndex] >= 100;
				if (flag)
				{
					LastStatusMs[playerSlotIndex] = now;
				}
				_poll = "player-status";
				int locomotion = Status(playerAgent, playerSlotIndex, flag);
				if (flag && isLocallyOwned)
				{
					_poll = "player-hands";
					Hands(playerAgent, playerSlotIndex);
				}
				if (now - LastMotionMs[playerSlotIndex] >= 50)
				{
					LastMotionMs[playerSlotIndex] = now;
					_poll = "player-motion";
					Motion(playerAgent, playerSlotIndex);
				}
				if (now - LastKitMs[playerSlotIndex] >= 250)
				{
					LastKitMs[playerSlotIndex] = now;
					_poll = "player-kit";
					Kit(playerAgent, playerSlotIndex);
				}
				if (now - LastGearMs[playerSlotIndex] >= 2000)
				{
					LastGearMs[playerSlotIndex] = now;
					_poll = "player-gear";
					Gear(playerAgent, playerSlotIndex);
					_poll = "player-boosters";
					Boosters(playerSlotIndex);
				}
				if (now - LastPlaceMs[playerSlotIndex] >= 500)
				{
					LastPlaceMs[playerSlotIndex] = now;
					_poll = "player-place";
					Place(playerAgent, playerSlotIndex);
				}
				if (isLocallyOwned)
				{
					_poll = "player-aim";
					Aim(playerAgent, playerSlotIndex);
				}
				if (isLocallyOwned || now - LastRemoteMs[playerSlotIndex] >= 33)
				{
					LastRemoteMs[playerSlotIndex] = now;
					_poll = "player-sample";
					SampleOne(pipeline, now, playerSlotIndex, playerAgent);
				}
				_poll = "player-body";
				if (!isLocallyOwned)
				{
					goto IL_0233;
				}
				SNet_Player owner = PartsOf(playerAgent, playerSlotIndex).Owner;
				if ((object)owner != null && owner.IsBot)
				{
					goto IL_0233;
				}
				BodyRecorder.Local(playerSlotIndex, PartsOf(playerAgent, playerSlotIndex).Inventory, locomotion, now);
				goto end_IL_0094;
				IL_0233:
				BodyRecorder.Read(playerAgent, playerSlotIndex, now);
				end_IL_0094:;
			}
			catch (Exception error)
			{
				Rec.Fail(_poll, error);
			}
		}
		for (int j = 0; j < 4; j++)
		{
			if (Present[j] && (num & (1 << j)) == 0)
			{
				Present[j] = false;
				pipeline.Forget(j);
			}
		}
		if (now - _lastObjectiveMs >= 500)
		{
			_lastObjectiveMs = now;
			Hooks.PollObjective();
			Hooks.PollMusic();
			Hooks.PollTimer();
			Hooks.PollSpitters();
		}
		if (now - _lastThrownMs >= 100)
		{
			_lastThrownMs = now;
			Hooks.PollThrown();
			Hooks.PollLights();
		}
		EnemyRecorder.Tick(pipeline, now);
		ShownRecorder.Tick();
		pipeline.Tick(now);
	}

	private static void FullState(BlockPipeline pipeline, uint nowMs)
	{
		Array.Fill(LastStatus, -1);
		Array.Fill<(long, long, long, long)>(LastMotion, (long.MinValue, 0L, 0L, 0L));
		Array.Clear(LastKit);
		ForgetExtras();
		Rec.States.Write(pipeline, nowMs);
		EnemyRecorder.Full(pipeline, nowMs);
		Il2CppSystem.Collections.Generic.List<PlayerAgent> playerAgentsInLevel = PlayerManager.PlayerAgentsInLevel;
		for (int i = 0; i < playerAgentsInLevel.Count; i++)
		{
			PlayerAgent playerAgent = playerAgentsInLevel[i];
			if (playerAgent == null || (uint)playerAgent.PlayerSlotIndex >= 4u)
			{
				continue;
			}
			int playerSlotIndex = playerAgent.PlayerSlotIndex;
			try
			{
				_poll = "player-status";
				Status(playerAgent, playerSlotIndex, pools: true);
				_poll = "player-motion";
				Motion(playerAgent, playerSlotIndex);
				_poll = "player-kit";
				Kit(playerAgent, playerSlotIndex);
				if (playerAgent.IsLocallyOwned)
				{
					_poll = "player-hands";
					Hands(playerAgent, playerSlotIndex);
				}
				_poll = "player-place";
				Place(playerAgent, playerSlotIndex);
				_poll = "player-boosters";
				Boosters(playerSlotIndex);
				if (playerAgent.IsLocallyOwned)
				{
					_poll = "player-aim";
					Aim(playerAgent, playerSlotIndex);
				}
				_poll = "player-sample";
				SampleOne(pipeline, nowMs, playerSlotIndex, playerAgent);
			}
			catch (Exception error)
			{
				Rec.Fail(_poll, error);
			}
		}
	}

	private static void SampleOne(BlockPipeline pipeline, uint now, int slot, PlayerAgent agent)
	{
		Vector3 position = agent.Position;
		Vector3 targetLookDir = agent.TargetLookDir;
		Vector3 vector = new Vector3(targetLookDir.x, targetLookDir.y, targetLookDir.z);
		Quaternion quaternion = ((Vec.SqrLength(vector) > 1E-06f) ? Quaternion.LookRotation(vector) : Vec.Identity);
		Dam_PlayerDamageBase damage = PartsOf(agent, slot).Damage;
		float num = ((damage == null) ? 0f : damage.HealthMax);
		byte state = (byte)((!(num <= 0f)) ? ((byte)Mathf.Clamp(Mathf.RoundToInt(127f * damage.Health / num), 0, 127)) : 0);
		pipeline.Sample(now, slot, position.x, position.y, position.z, quaternion.x, quaternion.y, quaternion.z, quaternion.w, state);
	}

	private static void ForgetExtras()
	{
		Array.Fill<(long, long, long)>(LastHands, (-1L, -1L, -1L));
		Array.Fill<(long, long, long)>(LastPlace, (-1L, -1L, -1L));
		Array.Clear(LastBoosters);
	}

	private static void Aim(PlayerAgent agent, int slot)
	{
		PlayerParts playerParts = PartsOf(agent, slot);
		SNet_Player owner = playerParts.Owner;
		if ((object)owner != null && owner.IsBot)
		{
			return;
		}
		FirstPersonItemHolder holder = playerParts.Holder;
		bool flag = holder != null && !holder.WasCollected && holder.ItemAimTrigger;
		ref sbyte reference = ref LastAim[slot];
		if (reference >= 0 && reference == 1 == flag)
		{
			_aimChangedMs = 0u;
			return;
		}
		if (reference >= 0)
		{
			if (_aimChangedMs == 0)
			{
				_aimChangedMs = Math.Max(1u, Now);
			}
			if (Now - _aimChangedMs < 40)
			{
				return;
			}
		}
		_aimChangedMs = 0u;
		reference = (flag ? ((sbyte)1) : ((sbyte)0));
		Rec.Begin().U((ulong)slot).U((ulong)(flag ? 1 : 0));
		Rec.EmitState(108, (ulong)slot, 0, 0);
	}

	private static void Hands(PlayerAgent agent, int slot)
	{
		PlayerParts playerParts = PartsOf(agent, slot);
		SNet_Player owner = playerParts.Owner;
		if ((object)owner == null || !owner.IsBot)
		{
			ItemEquippable obj = playerParts.Inventory?.WieldedItem;
			BulletWeapon bulletWeapon = obj?.TryCast<BulletWeapon>();
			MeleeWeaponFirstPerson meleeWeaponFirstPerson = obj?.TryCast<MeleeWeaponFirstPerson>();
			Hooks.NoteCharge(agent, meleeWeaponFirstPerson != null && meleeWeaponFirstPerson.CurrentState?.TryCast<MWS_ChargeUp>() != null);
			PlayerStamina stamina = agent.Stamina;
			(long, long, long) tuple = ((bulletWeapon == null) ? 0 : ((long)bulletWeapon.GetCurrentClip() + 1L), (bulletWeapon == null) ? 0 : bulletWeapon.ClipSize, (stamina == null) ? 0 : (1 + 5L * (long)Mathf.RoundToInt(stamina.StaminaRelative * 20f)));
			(long, long, long) tuple2 = tuple;
			(long, long, long) tuple3 = LastHands[slot];
			if (tuple2.Item1 != tuple3.Item1 || tuple2.Item2 != tuple3.Item2 || tuple2.Item3 != tuple3.Item3)
			{
				LastHands[slot] = tuple;
				Rec.Begin().U((ulong)slot).U((ulong)tuple.Item1)
					.U((ulong)tuple.Item2)
					.U(0uL)
					.U((ulong)tuple.Item3);
				Rec.Emit(62);
			}
		}
	}

	private static void Place(PlayerAgent agent, int slot)
	{
		LG_Zone lG_Zone = agent.CourseNode?.m_zone;
		(long, long, long) tuple = ((long)agent.DimensionIndex, (lG_Zone == null) ? 0 : ((long)lG_Zone.Alias + 1L), (lG_Zone == null) ? 0 : ((int)lG_Zone.Layer.m_type));
		(long, long, long) tuple2 = tuple;
		(long, long, long) tuple3 = LastPlace[slot];
		if (tuple2.Item1 != tuple3.Item1 || tuple2.Item2 != tuple3.Item2 || tuple2.Item3 != tuple3.Item3)
		{
			LastPlace[slot] = tuple;
			Rec.Begin().U((ulong)slot).U((ulong)tuple.Item1)
				.U((ulong)tuple.Item2)
				.U((ulong)tuple.Item3);
			Rec.Emit(88);
		}
	}

	private static void Boosters(int slot)
	{
		Il2CppReferenceArray<PlayerBoosterImplantState> il2CppReferenceArray = BoosterImplantManager.Current?.m_boosterPlayers;
		if (il2CppReferenceArray == null || slot >= il2CppReferenceArray.Length)
		{
			return;
		}
		Il2CppReferenceArray<pBoosterImplantData> il2CppReferenceArray2 = il2CppReferenceArray[slot]?.BoosterImplantDatas;
		if (il2CppReferenceArray2 == null)
		{
			return;
		}
		PayloadWriter payloadWriter = Rec.Begin().U((ulong)slot);
		Span<uint> span = stackalloc uint[il2CppReferenceArray2.Length];
		int num = 0;
		for (int i = 0; i < il2CppReferenceArray2.Length; i++)
		{
			if ((span[i] = il2CppReferenceArray2[i]?.BoosterImplantID ?? 0) != 0)
			{
				num++;
			}
		}
		payloadWriter.U((ulong)num);
		for (int j = 0; j < il2CppReferenceArray2.Length; j++)
		{
			uint num2 = span[j];
			if (num2 != 0)
			{
				pBoosterImplantData pBoosterImplantData = il2CppReferenceArray2[j];
				Il2CppStructArray<pBoosterEffectData> boosterEffectDatas = pBoosterImplantData.BoosterEffectDatas;
				int num3 = ((boosterEffectDatas != null) ? Math.Clamp(pBoosterImplantData.BoosterEffectCount, 0, boosterEffectDatas.Length) : 0);
				payloadWriter.U(num2).U((ulong)Math.Max(0, pBoosterImplantData.UseCount)).U((ulong)num3);
				for (int k = 0; k < num3; k++)
				{
					payloadWriter.U(boosterEffectDatas[k].BoosterEffectID).S((long)Math.Round(boosterEffectDatas[k].EffectValue * 1000f));
				}
			}
		}
		ReadOnlySpan<byte> built = Rec.Built;
		byte[] array = LastBoosters[slot];
		if (array == null || !built.SequenceEqual(array))
		{
			LastBoosters[slot] = built.ToArray();
			Rec.Emit(86);
		}
	}

	private static void Motion(PlayerAgent agent, int slot)
	{
		PlayerLocomotion locomotion = PartsOf(agent, slot).Locomotion;
		float num = (agent.IsLocallyOwned ? (MathF.Asin(Math.Clamp(agent.TargetLookDir.y, -1f, 1f)) / 1.2217305f) : (BodyRecorder.BodyOf(agent, slot)?.GetFloat(BodyRecorder.AimParameter) ?? 0f));
		(long, long, long, long) tuple = ((long)MathF.Round(locomotion.m_animVelFwd / 0.05f), (long)MathF.Round(locomotion.m_animVelRight / 0.05f), (long)MathF.Round(Mathf.Clamp01(locomotion.m_crouch) / 0.05f), (long)MathF.Round(num / 0.05f));
		(long, long, long, long) tuple2 = tuple;
		(long, long, long, long) tuple3 = LastMotion[slot];
		if (tuple2.Item1 != tuple3.Item1 || tuple2.Item2 != tuple3.Item2 || tuple2.Item3 != tuple3.Item3 || tuple2.Item4 != tuple3.Item4)
		{
			LastMotion[slot] = tuple;
			Rec.Begin().U((ulong)slot).S(tuple.Item1)
				.S(tuple.Item2)
				.U((ulong)tuple.Item3)
				.S(tuple.Item4);
			Rec.Emit(54);
		}
	}

	private static void Kit(PlayerAgent agent, int slot)
	{
		PlayerParts playerParts = PartsOf(agent, slot);
		SNet_Player owner = playerParts.Owner;
		if (owner == null)
		{
			return;
		}
		if (playerParts.Backpack == null && PlayerBackpackManager.TryGetBackpack(owner, out var backpack))
		{
			playerParts.Backpack = backpack;
		}
		PlayerBackpack backpack2 = playerParts.Backpack;
		if (backpack2 == null)
		{
			return;
		}
		PayloadWriter payloadWriter = Rec.Begin().U((ulong)slot).U(ItemIn(backpack2, InventorySlot.ResourcePack))
			.U((ulong)Math.Max(0, PlayerBackpackManager.GetBulletsInPack(AmmoType.ResourcePackRel, owner)))
			.U(ItemIn(backpack2, InventorySlot.Consumable))
			.U((ulong)Math.Max(0, PlayerBackpackManager.GetBulletsInPack(AmmoType.CurrentConsumable, owner)))
			.U(ItemIn(backpack2, InventorySlot.InLevelCarry))
			.U((ulong)(playerParts.Inventory.FlashlightEnabled ? 1 : 0));
		Il2CppSystem.Collections.Generic.List<Il2CppSystem.Collections.Generic.List<PocketItem>> pocketItemsGroups = backpack2.PocketItemsGroups;
		Pockets.Clear();
		int i = 0;
		for (int count = pocketItemsGroups.Count; i < count; i++)
		{
			Il2CppSystem.Collections.Generic.List<PocketItem> list = pocketItemsGroups[i];
			int j = 0;
			for (int count2 = list.Count; j < count2; j++)
			{
				Pockets.Add(list[j].itemID);
			}
		}
		payloadWriter.U((ulong)Pockets.Count);
		foreach (uint pocket in Pockets)
		{
			payloadWriter.U(pocket);
		}
		ReadOnlySpan<byte> built = Rec.Built;
		byte[] array = LastKit[slot];
		if (array == null || !built.SequenceEqual(array))
		{
			LastKit[slot] = built.ToArray();
			Rec.Emit(55);
		}
	}

	private static ulong ItemIn(PlayerBackpack backpack, InventorySlot slot)
	{
		if (!backpack.TryGetBackpackItem(slot, out var backpackItem) || backpackItem == null)
		{
			return 0uL;
		}
		return backpackItem.ItemID;
	}

	internal static void NoteLoadout(int slot, string loadout)
	{
		LastLoadout[slot] = loadout;
		LastLoadoutKey[slot] = -1L;
	}

	internal static void ForgetLoadouts()
	{
		Array.Clear(LastLoadout);
		Array.Fill(LastLoadoutKey, -1L);
	}

	private static void Gear(PlayerAgent agent, int slot)
	{
		SNet_Player owner = PartsOf(agent, slot).Owner;
		if (owner == null)
		{
			return;
		}
		long num = Session.LoadoutKey(owner);
		if (num >= 0 && num == LastLoadoutKey[slot])
		{
			return;
		}
		LastLoadoutKey[slot] = num;
		string text = Session.Loadout(owner);
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		string text2 = LastLoadout[slot];
		if (text2 == null)
		{
			ReplayHeader header = Session.Header;
			if (header != null)
			{
				foreach (PlayerEntry player in header.Players)
				{
					if (player.Slot == slot)
					{
						text2 = player.Loadout;
					}
				}
			}
		}
		if (text == text2)
		{
			LastLoadout[slot] = text;
		}
		else
		{
			Hooks.GearChanged(owner, slot, text);
		}
	}

	private static int Status(PlayerAgent agent, int slot, bool pools)
	{
		PlayerParts playerParts = PartsOf(agent, slot);
		SNet_Player owner = playerParts.Owner;
		Span<int> span = LastStatus.AsSpan(slot * 7, 7);
		Span<int> span2 = stackalloc int[7];
		PlayerLocomotion.PLOC_State currentStateEnum = playerParts.Locomotion.m_currentStateEnum;
		span2[0] = (int)currentStateEnum;
		span2[1] = (int)playerParts.Inventory.WieldedSlot;
		if (pools || span[2] < 0)
		{
			span2[2] = ((!(playerParts.Damage == null)) ? Mathf.RoundToInt(100f * playerParts.Damage.Infection) : 0);
			span2[3] = ((!(owner == null)) ? PlayerBackpackManager.GetBulletsInPack(AmmoType.Standard, owner) : 0);
			span2[4] = ((!(owner == null)) ? PlayerBackpackManager.GetBulletsInPack(AmmoType.Special, owner) : 0);
			span2[5] = ((!(owner == null)) ? PlayerBackpackManager.GetBulletsInPack(AmmoType.Class, owner) : 0);
		}
		else
		{
			span.Slice(2, 4).CopyTo(span2.Slice(2));
		}
		span2[6] = ((currentStateEnum == PlayerLocomotion.PLOC_State.Downed) ? 1 : 0);
		if (span2.SequenceEqual(span))
		{
			return (int)currentStateEnum;
		}
		span2.CopyTo(span);
		PayloadWriter payloadWriter = Rec.Begin().U((ulong)slot);
		for (int i = 0; i < 7; i++)
		{
			payloadWriter.U((ulong)Math.Max(0, span2[i]));
		}
		Rec.Emit(10);
		return (int)currentStateEnum;
	}
}
