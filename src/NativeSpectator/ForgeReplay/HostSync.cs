using System;
using Enemies;
using HawReplayFoundation;

namespace ForgeReplay;

internal static class HostSync
{
	private sealed class Receiver : HostLink.IRecords
	{
		public void OnHit(in HostHit hit)
		{
			int num = EnemyRecorder.EntityOfGlobal(hit.Key);
			if (num >= 0)
			{
				HostLink.WriteHit(Rec.Begin(), num, in hit);
				Rec.Emit(104);
			}
		}

		public void OnWake(in HostWake wake)
		{
			int num = EnemyRecorder.EntityOfGlobal(wake.Key);
			if (num >= 0)
			{
				HostLink.WriteWake(Rec.Begin(), num, wake.HasPropagator ? EnemyRecorder.EntityOfGlobal(wake.PropagatorKey) : (-1), in wake);
				Rec.Emit(105);
			}
		}

		public void OnSnapshot(int mask, ReadOnlySpan<HostTotals> totals)
		{
			_linked = true;
			HostLink.WriteLink(Rec.Begin(), live: true, mask, totals);
			Rec.Emit(106);
		}

		public void OnHurt(in HostHurt hurt)
		{
			int entity = ((hurt.EnemyKey == 0) ? (-1) : EnemyRecorder.EntityOfGlobal(hurt.EnemyKey));
			HostLink.WriteHurt(Rec.Begin(), in hurt, entity);
			Rec.Emit(111);
		}

		public void OnSupply(in HostSupply supply)
		{
			HostLink.WriteSupply(Rec.Begin(), in supply);
			Rec.Emit(109);
		}

		public void OnPack(in HostPack pack)
		{
			HostLink.WritePack(Rec.Begin(), in pack);
			Rec.Emit(110);
		}

		public void OnRay(in HostRay ray)
		{
			HostLink.WriteRay(Rec.Begin(), in ray);
			Rec.Emit(112);
		}

		void HostLink.IRecords.OnHit(in HostHit hit)
		{
			OnHit(in hit);
		}

		void HostLink.IRecords.OnWake(in HostWake wake)
		{
			OnWake(in wake);
		}

		void HostLink.IRecords.OnHurt(in HostHurt hurt)
		{
			OnHurt(in hurt);
		}

		void HostLink.IRecords.OnSupply(in HostSupply supply)
		{
			OnSupply(in supply);
		}

		void HostLink.IRecords.OnPack(in HostPack pack)
		{
			OnPack(in pack);
		}

		void HostLink.IRecords.OnRay(in HostRay ray)
		{
			OnRay(in ray);
		}
	}

	private const uint SendEveryMs = 100u;

	private const uint SnapshotEveryMs = 20000u;

	private static NetChannel? _net;

	private static NetBytes _records = null;

	private static readonly HostLink.Writer Out = new HostLink.Writer();

	private static readonly HostTotals[] Totals = new HostTotals[4];

	private static uint _openMs;

	private static uint _snapshotMs;

	private static bool _resnap;

	private static bool _linked;
	private static int _syncRound;
	private static int _syncGate;

	private static readonly Receiver Sink = new Receiver();

	private static uint Clock => (uint)Environment.TickCount64;

	internal static bool Sending
	{
		get
		{
			NetChannel net = _net;
			if (net != null && net.IsHost && net.AnyPeer)
			{
				return Rec.On;
			}
			return false;
		}
	}

	internal static void Install()
	{
		NetChannel netChannel = Net.Open("NAinfini.ForgeReplay");
		netChannel.Content = "frpl-" + 13u;
		_records = netChannel.Bytes("records", 3, OnData, NetDelivery.Reliable, 1000);
		netChannel.PeerSynced += delegate
		{
			_resnap = true;
		};
		_net = netChannel;
		Net.WorldChanged += WorldChanged;
	}

	private static uint Offset()
	{
		uint clock = Clock;
		if (Out.Empty)
		{
			_openMs = clock;
		}
		return Math.Min(clock - _openMs, 600000u);
	}

	internal static void Hit(EnemyAgent enemy, int kind, int slot, int limbType, bool lethal, bool behind, float taken, uint gear, float distanceMetres)
	{
		if (Sending && (uint)slot <= 3u && (uint)kind <= 3u)
		{
			uint ageMs = Offset();
			HostLink.Writer @out = Out;
			HostHit hit = new HostHit(enemy.GlobalID, kind, slot, Math.Clamp(limbType, 0, 2), lethal, behind, (uint)Math.Clamp((int)MathF.Round(taken * 10f), 0, 100000), gear, (uint)Math.Clamp((int)MathF.Round(distanceMetres * 100f), 0, 100000), ageMs);
			@out.Hit(in hit);
			if (Out.Full)
			{
				Flush();
			}
		}
	}

	internal static void Wake(EnemyAgent enemy, bool propagated, bool heard, int detection, int player, int action, int propagatorEntity)
	{
		if (Sending)
		{
			uint ageMs = Offset();
			HostLink.Writer @out = Out;
			ushort key;
			HostWake wake = new HostWake(enemy.GlobalID, propagated, heard, (detection >= 0 && detection < 7) ? detection : 7, Math.Clamp(player, 0, 4), Math.Clamp(action, 0, 15), EnemyRecorder.KeyOf(propagatorEntity, out key), key, ageMs);
			@out.Wake(in wake);
			if (Out.Full)
			{
				Flush();
			}
		}
	}

	internal static void Hurt(int slot, int kind, float damage, int fromPlayer, ushort enemyKey)
	{
		if (Sending && (uint)slot <= 3u && (uint)kind <= 6u && fromPlayer <= 3)
		{
			uint ageMs = Offset();
			HostLink.Writer @out = Out;
			HostHurt hurt = new HostHurt(slot, kind, fromPlayer, enemyKey, (uint)Math.Clamp((int)MathF.Round(damage * 10f), 0, 1000000), ageMs);
			@out.Hurt(in hurt);
			if (Out.Full)
			{
				Flush();
			}
		}
	}

	internal static void Supply(int giver, int receiver, int kind)
	{
		if (Sending && (uint)giver <= 3u && (uint)receiver <= 3u && (uint)kind <= 2u)
		{
			uint ageMs = Offset();
			HostLink.Writer @out = Out;
			HostSupply supply = new HostSupply(giver, receiver, kind, ageMs);
			@out.Supply(in supply);
			if (Out.Full)
			{
				Flush();
			}
		}
	}

	internal static void Pack(int slot)
	{
		if (Sending && (uint)slot <= 3u)
		{
			uint ageMs = Offset();
			HostLink.Writer @out = Out;
			HostPack pack = new HostPack(slot, ageMs);
			@out.Pack(in pack);
			if (Out.Full)
			{
				Flush();
			}
		}
	}

	internal static void Ray(int slot, bool hit)
	{
		if (Sending && (uint)slot <= 3u)
		{
			uint ageMs = Offset();
			HostLink.Writer @out = Out;
			HostRay ray = new HostRay(slot, hit, ageMs);
			@out.Ray(in ray);
			if (Out.Full)
			{
				Flush();
			}
		}
	}

	private static void Send(byte[] packet)
	{
		// ForgeCore broadcast gate: HawCore Ready+authoritative suppresses the ForgeCore send;
		// legacy ForgeCore sends each key once; Disabled sends nothing.
		var compat = Plugin.Compat;
		if (compat != null && !compat.AllowBroadcast("hostsync|" + _syncRound + "|" + System.Threading.Interlocked.Increment(ref _syncGate)))
		{
			return;
		}
		_records.Broadcast(packet);
	}

	private static void Flush()
	{
		if (!Out.Empty)
		{
			Send(Out.Seal());
		}
	}

	private static void HostTick(uint now)
	{
		if (!Rec.On)
		{
			if (!Out.Empty)
			{
				Out.Reset();
			}
		}
		else if (_resnap || now - _snapshotMs >= 20000)
		{
			_resnap = false;
			_snapshotMs = now;
			Flush();
			PlayerRecorder.SnapshotTotals(Totals);
			Out.Snapshot(15, Totals);
			Send(Out.Seal());
		}
		else if (!Out.Empty && now - _openMs >= 100)
		{
			Flush();
		}
	}

	private static void WorldChanged(NetWorld world)
	{
		NetWorldReason reason = world.Reason;
		if ((uint)((int)reason - 4) > (uint)NetWorldReason.Session)
		{
			return;
		}
		_resnap = true;
		if (world.Reason != NetWorldReason.Checkpoint)
		{
			Out.Reset();
			if (_linked && Rec.On)
			{
				HostLink.WriteLink(Rec.Begin(), live: false, 0, default(ReadOnlySpan<HostTotals>));
				Rec.Emit(106);
			}
			_linked = false;
		}
	}

	internal static void Tick()
	{
		NetChannel net = _net;
		if (net != null && net.IsHost)
		{
			HostTick(Clock);
		}
	}

	internal static void RecordingStarted()
	{
		_syncRound++;
		Plugin.Compat?.BeginRound("hostsync-" + _syncRound);
		Out.Reset();
		_resnap = true;
		_snapshotMs = 0u;
		_linked = false;
	}

	private static void OnData(ulong sender, byte[] data)
	{
		NetChannel net = _net;
		if (net == null || !net.FromHost(sender) || !Rec.On)
		{
			return;
		}
		try
		{
			if (!HostLink.Read(data, Sink))
			{
				Net.Drop("replay-sync-malformed");
				Plugin.Logger.ErrorOnce("A malformed host record packet was dropped.");
			}
		}
		catch (Exception error)
		{
			Rec.Fail("host-sync", error);
		}
	}
}
