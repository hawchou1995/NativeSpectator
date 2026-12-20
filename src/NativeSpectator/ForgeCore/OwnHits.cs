using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Agents;
using Enemies;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeCore;

internal static class OwnHits
{
	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	private struct Settled
	{
		public float Damage;

		public float Health;

		public float HealthMax;

		public uint EnemyType;

		public pAgent Enemy;

		public byte Killed;

		public byte Hits;

		public ushort Stamp;

		public byte Count;
	}

	private struct Pending
	{
		public ulong To;

		public Dam_EnemyDamageBase Receiver;

		public pAgent Enemy;

		public float Damage;

		public float Health;

		public float HealthMax;

		public byte Hits;

		public byte Count;

		public Vector3 At;
	}

	private struct Told
	{
		public IntPtr Receiver;

		public pAgent Enemy;

		public float Health;
	}

	internal const string Channel = "HawChow.NativeSpectator.Core.Combat";

	private const float HealthReportsPerSecond = 30f;

	private static NetEvent<Settled>? _send;

	private static NetBytes? _health;

	private static NetBytes? _healthAll;

	private static NetChannel? _channel;

	private static bool _watching;

	private static bool _silentLogged;

	private static ushort _stamp;

	private static float _nextReport;

	private static readonly int HandleBytes = Unsafe.SizeOf<pAgent>();

	private static readonly List<Told> Changed = new List<Told>(32);

	private const int CountedSlots = 4;

	private static readonly Dictionary<IntPtr, uint> Counts = new Dictionary<IntPtr, uint>(64);

	private static readonly List<Pending> Waiting = new List<Pending>(8);

	private static readonly Dictionary<IntPtr, (ulong Lookup, int Slot)> Hearers = new Dictionary<IntPtr, (ulong, int)>(4);

	private static int _hearersFrame = -1;

	private static bool Reporting
	{
		get
		{
			if (_health != null && Session.IsHost)
			{
				return _channel.AnyPeer;
			}
			return false;
		}
	}

	internal static bool HostAnswers
	{
		get
		{
			if (_channel != null)
			{
				return _channel.HostPeer != 0;
			}
			return false;
		}
	}

	private static byte Counted(IntPtr receiver, int slot, bool add)
	{
		if ((slot < 0 || slot >= 4) ? true : false)
		{
			return 0;
		}
		Counts.TryGetValue(receiver, out var value);
		byte b = (byte)(value >> slot * 8);
		if (!add)
		{
			return b;
		}
		b++;
		Counts[receiver] = (value & (uint)(~(255 << slot * 8))) | (uint)(b << slot * 8);
		return b;
	}

	internal static float Health(Dam_EnemyDamageBase receiver)
	{
		return receiver.Health;
	}

	internal static uint TypeOf(Dam_EnemyDamageBase receiver)
	{
		return (receiver.Owner?.EnemyData)?.persistentID ?? 0;
	}

	internal static bool Handle(Dam_EnemyDamageBase receiver, out pAgent handle)
	{
		handle = default(pAgent);
		EnemyAgent owner = receiver.Owner;
		if (owner == null)
		{
			return false;
		}
		handle.Set(owner);
		return true;
	}

	internal static long Key(pAgent handle)
	{
		ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref handle, 1));
		if (bytes.Length > 8)
		{
			return (long)Fnv.Hash64(bytes);
		}
		long reference = 0L;
		bytes.CopyTo(MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref reference, 1)));
		return reference;
	}

	internal static void Open()
	{
		try
		{
			_channel = Net.Open("HawChow.NativeSpectator.Core.Combat");
			_send = _channel.Event<Settled>("own-hit", Receive);
			_health = _channel.Bytes("health", 2, HealthTold, NetDelivery.Lossy);
			_healthAll = _channel.Bytes("health-all", 2, HealthTold);
			_channel.PeerSynced += delegate(ulong player)
			{
				if (Session.IsHost)
				{
					Watch();
					ReportAll(player);
				}
			};
			_channel.PeerSilent += HostSilent;
			_channel.Refused += delegate(ulong player, string _)
			{
				HostSilent(player);
			};
		}
		catch (Exception ex)
		{
			_send = null;
			_health = (_healthAll = null);
			Plugin.Logger.Error("core-own-hits-off", "Hits of clients are not reported to them (Combat.OwnHitSettled hears only the host's own) and no enemy health is told: ForgeCore's combat channel could not open: " + ex);
		}
	}

	internal static void Watch()
	{
		if (!_watching)
		{
			_watching = true;
			GameHooks.EnemyDamageReceived.Around<(float, ulong, bool, int)>(Before, After);
			GameHooks.EnemyHitSent.Before(Sent);
			GameHooks.EnemyDead.Before(Gone);
			GameHooks.EnemyDespawned.Before(Gone);
			Net.WorldChanged += delegate
			{
				Changed.Clear();
				Counts.Clear();
				Waiting.Clear();
				Hearers.Clear();
				_nextReport = 0f;
				Combat.ClearPredictions();
			};
			Frame.OnLateUpdate("HawChow.NativeSpectator.Core", Flush);
		}
	}

	private static void Flush()
	{
		for (int i = 0; i < Waiting.Count; i++)
		{
			Pending hit = Waiting[i];
			Settle(in hit, killed: false, 0u);
		}
		Waiting.Clear();
		Combat.ExpirePredictions();
		if (Changed.Count != 0 && !(Frame.UnscaledTime < _nextReport))
		{
			_nextReport = Frame.UnscaledTime + 1f / 30f;
			if (Reporting)
			{
				Report(_health, 0uL, Changed);
			}
			Changed.Clear();
		}
	}

	private static void Report(NetBytes message, ulong to, List<Told> rows)
	{
		int num = HandleBytes + 4 + 4;
		int num2 = 1022 / num;
		for (int i = 0; i < rows.Count; i += num2)
		{
			int num3 = Math.Min(num2, rows.Count - i);
			byte[] array = new byte[2 + num3 * num];
			ushort value = ++_stamp;
			MemoryMarshal.Write(array, ref value);
			for (int j = 0; j < num3; j++)
			{
				Told told = rows[i + j];
				int num4 = 2 + j * num;
				MemoryMarshal.Write(array.AsSpan(num4), ref told.Enemy);
				MemoryMarshal.Write(array.AsSpan(num4 + HandleBytes), ref told.Health);
				Counts.TryGetValue(told.Receiver, out var value2);
				MemoryMarshal.Write(array.AsSpan(num4 + HandleBytes + 4), ref value2);
			}
			if (to == 0L)
			{
				message.Broadcast(array);
			}
			else
			{
				message.To(to, array);
			}
		}
	}

	private static void ReportAll(ulong player)
	{
		if (_healthAll == null)
		{
			return;
		}
		try
		{
			List<Told> list = new List<Told>();
			ReadOnlySpan<EnemyAgent> live = Enemies.Live;
			for (int i = 0; i < live.Length; i++)
			{
				EnemyAgent enemyAgent = live[i];
				Dam_EnemyDamageBase dam_EnemyDamageBase = ((enemyAgent == null) ? null : enemyAgent.Damage);
				if (!(dam_EnemyDamageBase == null))
				{
					float num = Health(dam_EnemyDamageBase);
					if (!(num <= 0f) && !(num >= dam_EnemyDamageBase.HealthMax))
					{
						Told told = default(Told);
						told.Receiver = dam_EnemyDamageBase.Pointer;
						told.Health = num;
						Told item = told;
						item.Enemy.Set(enemyAgent);
						list.Add(item);
					}
				}
			}
			Report(_healthAll, player, list);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-enemy-health-report-failed", "Telling player " + player + " the health of the enemies already hurt failed; that player's bars and kill predictions start from full health for them: " + ex);
		}
	}

	private static void HealthTold(ulong sender, byte[] body)
	{
		if (!_channel.FromHost(sender))
		{
			if (Net.FirstDrop("HawChow.NativeSpectator.Core.Combat", "net-not-host"))
			{
				Net.NoteDrop("HawChow.NativeSpectator.Core.Combat", "net-not-host", "enemy health from player " + sender + ", who is not the host");
			}
			return;
		}
		int num = HandleBytes + 4 + 4;
		if (body.Length < 2 || (body.Length - 2) % num != 0)
		{
			if (Net.FirstDrop("HawChow.NativeSpectator.Core.Combat", "net-body-malformed"))
			{
				Net.NoteDrop("HawChow.NativeSpectator.Core.Combat", "net-body-malformed", "enemy health of " + body.Length + " bytes");
			}
		}
		else if (_watching)
		{
			ushort stamp = MemoryMarshal.Read<ushort>(body);
			PlayerAgent local = Players.Local;
			int num2 = ((local == null) ? (-1) : local.PlayerSlotIndex);
			int num3 = ((num2 >= 0 && num2 < 4) ? (HandleBytes + 4 + num2) : (-1));
			for (int i = 2; i < body.Length; i += num)
			{
				Combat.EnemyHealthTold(Key(MemoryMarshal.Read<pAgent>(body.AsSpan(i))), MemoryMarshal.Read<float>(body.AsSpan(i + HandleBytes)), stamp, (byte)((num3 >= 0) ? body[i + num3] : 0));
			}
		}
	}

	private static void Note(Dam_EnemyDamageBase receiver, float health)
	{
		IntPtr pointer = receiver.Pointer;
		for (int i = 0; i < Changed.Count; i++)
		{
			if (!(Changed[i].Receiver != pointer))
			{
				Told value = Changed[i];
				value.Health = health;
				Changed[i] = value;
				return;
			}
		}
		Told told = default(Told);
		told.Receiver = pointer;
		told.Health = health;
		Told item = told;
		if (Handle(receiver, out item.Enemy))
		{
			Changed.Add(item);
		}
	}

	private static void Settle(in Pending hit, bool killed, uint type)
	{
		if (hit.To == 0L)
		{
			OwnHit hit2 = new OwnHit(hit.Receiver, hit.Damage, hit.Health, hit.HealthMax, killed, type, 0L);
			Combat.SettleHere(in hit2, Key(hit.Enemy), hit.At);
			return;
		}
		_send.To(hit.To, new Settled
		{
			Damage = hit.Damage,
			Health = hit.Health,
			HealthMax = hit.HealthMax,
			EnemyType = type,
			Enemy = hit.Enemy,
			Killed = (killed ? ((byte)1) : ((byte)0)),
			Hits = hit.Hits,
			Stamp = ++_stamp,
			Count = hit.Count
		});
	}

	private static void Sent((Dam_EnemyDamageBase Receiver, Agent? Source, Vector3 Position, float Damage) call)
	{
		if (call.Source == null || Session.IsHost || !Combat.OwnHitHeard)
		{
			return;
		}
		try
		{
			PlayerAgent local = Players.Local;
			if (local != null && local.Pointer == call.Source.Pointer)
			{
				Combat.Predict(call.Receiver, call.Position, call.Damage);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-own-hit-prediction-failed", "Predicting the local player's hit failed; it shows when the host settles it: " + ex);
		}
	}

	private static void Gone(EnemyAgent enemy)
	{
		try
		{
			pAgent handle = default(pAgent);
			handle.Set(enemy);
			Combat.ForgetEnemy(Key(handle));
			if (Counts.Count > 0)
			{
				Dam_EnemyDamageBase damage = enemy.Damage;
				if ((object)damage != null)
				{
					Counts.Remove(damage.Pointer);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-own-hit-prediction-failed", "Forgetting an enemy's reported health failed: " + ex);
		}
	}

	private static (float Health, ulong To, bool Heard, int Slot) Before(EnemyDamageCall call)
	{
		if (!NativeObjects.Is<Dam_EnemyDamageBase>(call.Receiver))
		{
			return default((float, ulong, bool, int));
		}
		ulong to;
		int slot;
		bool flag = Hearer(call.Source, out to, out slot);
		if (!flag && !Reporting)
		{
			return default((float, ulong, bool, int));
		}
		return (Health: Health(call.Receiver), To: to, Heard: flag, Slot: slot);
	}

	private static bool Hearer(Agent? source, out ulong to, out int slot)
	{
		to = 0uL;
		slot = -1;
		if (source == null || !NativeObjects.Is<PlayerAgent>(source))
		{
			return false;
		}
		if (_hearersFrame != Frame.Count)
		{
			Hearers.Clear();
			_hearersFrame = Frame.Count;
		}
		if (!Hearers.TryGetValue(source.Pointer, out (ulong, int) value))
		{
			SNet_Player sNet_Player = source.TryCast<PlayerAgent>()?.Owner;
			if (sNet_Player == null)
			{
				return false;
			}
			value = (Hearers[source.Pointer] = (sNet_Player.Lookup, sNet_Player.PlayerSlotIndex()));
		}
		slot = value.Item2;
		ulong item = value.Item1;
		to = ((item == Session.LocalLookup) ? 0 : item);
		if (to != 0L)
		{
			if (_send != null)
			{
				return Session.IsHost;
			}
			return false;
		}
		return Combat.OwnHitHeard;
	}

	private static void After(EnemyDamageCall call, (float Health, ulong To, bool Heard, int Slot) before, bool ran)
	{
		if (before.Health <= 0f)
		{
			return;
		}
		Dam_EnemyDamageBase receiver = call.Receiver;
		float num = Math.Max(0f, Health(receiver));
		if (num != before.Health && Reporting)
		{
			Note(receiver, num);
		}
		if (!before.Heard)
		{
			return;
		}
		float num2 = Math.Max(0f, before.Health - num);
		int num3 = -1;
		for (int i = 0; i < Waiting.Count; i++)
		{
			if (Waiting[i].To == before.To && Waiting[i].Receiver.Pointer == receiver.Pointer)
			{
				num3 = i;
				break;
			}
		}
		Pending hit;
		if (num3 >= 0)
		{
			hit = Waiting[num3];
			hit.Damage += num2;
			hit.Health = num;
		}
		else
		{
			Pending pending = default(Pending);
			pending.To = before.To;
			pending.Receiver = receiver;
			pending.Damage = num2;
			pending.Health = num;
			pending.HealthMax = receiver.HealthMax;
			hit = pending;
			Handle(receiver, out hit.Enemy);
		}
		hit.Hits++;
		if (before.To != 0L)
		{
			hit.Count = Counted(receiver.Pointer, before.Slot, add: true);
		}
		hit.At = call.Position;
		if (num > 0f && hit.Hits < byte.MaxValue)
		{
			if (num3 >= 0)
			{
				Waiting[num3] = hit;
			}
			else
			{
				Waiting.Add(hit);
			}
			return;
		}
		if (num3 >= 0)
		{
			Waiting.RemoveAt(num3);
		}
		Settle(in hit, num <= 0f, (num <= 0f) ? TypeOf(receiver) : 0u);
	}

	private static void Receive(ulong sender, Settled message)
	{
		if (!_channel.FromHost(sender))
		{
			if (Net.FirstDrop("HawChow.NativeSpectator.Core.Combat", "net-not-host"))
			{
				Net.NoteDrop("HawChow.NativeSpectator.Core.Combat", "net-not-host", "a settled hit from player " + sender + ", who is not the host");
			}
		}
		else
		{
			Agent comp;
			OwnHit hit = new OwnHit((!message.Enemy.TryGet(out comp)) ? null : comp.TryCast<EnemyAgent>()?.Damage, message.Damage, message.Health, message.HealthMax, message.Killed != 0, message.EnemyType, 0L);
			Combat.Settle(in hit, Key(message.Enemy), message.Hits, message.Stamp, message.Count);
		}
	}

	private static void HostSilent(ulong player)
	{
		if (!_silentLogged && Combat.OwnHitHeard && !Session.IsHost && player == GameEvents.Master)
		{
			_silentLogged = true;
			Plugin.Logger.Error("core-own-hits-host-silent", "The host (player " + player + ") runs no ForgeCore that reports settled hits: this player's hits and kills on enemies are not heard here (Combat.OwnHitSettled stays silent and Combat.OwnHitPredicted is never confirmed; skins count no kills).");
		}
	}
}
