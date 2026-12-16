using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ForgeCore;

internal sealed class NetNode
{
	private sealed class Peer
	{
		internal bool Greeted;

		internal bool Answered;

		internal bool ReportedSilent;

		internal double GreetedAt;

		internal int Retries;
	}

	private sealed class Bulk
	{
		internal NetChannel.Route Route;

		internal ulong To;

		internal byte[] Head;

		internal byte[] Body;

		internal int Offset;

		internal NetWorld Stamp;
	}

	internal const double AnswerSeconds = 10.0;

	internal const int GreetingRetries = 2;

	private const double RosterRetrySeconds = 5.0;

	private const double AskSeconds = 2.0;

	internal const int ChunkBytes = 1024;

	internal const int RateBytes = 983040;

	internal const int BurstBytes = 32768;

	internal const int QueueBytes = 4194304;

	private const int MaxControlBytes = 524288;

	private const string HelloEvent = "Forge/hello";

	private const string WorldEvent = "Forge/world";

	private const string FormatsEvent = "Forge/formats";

	private const byte HelloVersion = 1;

	internal readonly INetTransport Transport;

	internal Func<float> Clock = () => 0f;

	private readonly ModLog _log;

	private readonly List<NetChannel> _channels = new List<NetChannel>();

	private readonly Dictionary<string, NetChannel> _byName = new Dictionary<string, NetChannel>(StringComparer.Ordinal);

	private readonly Dictionary<ulong, Peer> _peers = new Dictionary<ulong, Peer>();

	private readonly ulong[] _members = new ulong[8];

	private readonly ulong[] _roster = new ulong[8];

	private readonly ulong[] _added = new ulong[8];

	private readonly ulong[] _removed = new ulong[8];

	private readonly List<ulong> _gone = new List<ulong>(4);

	private readonly List<Bulk> _bulk = new List<Bulk>();

	private int _bulkTurn;

	private readonly List<(NetChannel.IPart Part, ulong To)> _resync = new List<(NetChannel.IPart, ulong)>();

	private readonly List<(NetChannel.IPart Part, ulong To)> _resyncing = new List<(NetChannel.IPart, ulong)>();

	private int _memberCount;

	private int _addedCount;

	private int _removedCount;

	private long _queuedBytes;

	private ulong _host;

	private ulong _local;

	private ulong _unlisted;

	private double _now;

	private double _nextSilent = double.PositiveInfinity;

	private double _unlistedSince;

	private double _askedAt;

	private double _tokens = 32768.0;

	private double _budgetAt = double.NaN;

	private bool _sessionChanged = true;

	private bool _greetAgain;

	private bool _observed;

	private bool _predicted;

	private NetWorld _world;

	private uint _highest;

	internal ulong Local => _local;

	internal ulong Host => _host;

	internal bool IsHost
	{
		get
		{
			if (_host != 0L)
			{
				return _host == _local;
			}
			return false;
		}
	}

	internal double Now => _now;

	internal int MemberCount => _memberCount;

	internal NetWorld World => _world;

	internal event Action<NetWorld>? WorldChanged;

	internal NetNode(INetTransport transport, string logId)
	{
		Transport = transport;
		_log = Log.For(logId);
		transport.Register("Forge/hello", delegate(ulong sender, byte[] data)
		{
			byte[] data4 = data;
			Control(delegate
			{
				ReceiveHello(sender, data4);
			}, data4);
		});
		transport.Register("Forge/world", delegate(ulong sender, byte[] data)
		{
			byte[] data3 = data;
			Control(delegate
			{
				ReceiveWorld(sender, data3);
			}, data3);
		});
		transport.Register("Forge/formats", delegate(ulong sender, byte[] data)
		{
			byte[] data2 = data;
			Control(delegate
			{
				ReceiveFormats(sender, data2);
			}, data2);
		});
	}

	private void Control(Action work, byte[] data)
	{
		if (data == null || data.Length > 524288)
		{
			if (Net.FirstDrop(_log.ModId, "net-body-oversized"))
			{
				Net.NoteDrop(_log.ModId, "net-body-oversized", "a handshake message was missing or too large");
			}
			return;
		}
		try
		{
			Settle();
			work();
		}
		catch (Exception ex)
		{
			_log.ErrorOnce("core-handshake-failed", "ForgeCore's handshake failed: " + ex);
		}
	}

	internal NetChannel Open(string modId)
	{
		if (string.IsNullOrWhiteSpace(modId))
		{
			throw new ArgumentException("Name the mod (its plugin GUID).", "modId");
		}
		if (_byName.ContainsKey(modId))
		{
			throw new InvalidOperationException(modId + " already opened its channel.");
		}
		NetChannel netChannel = new NetChannel(this, modId);
		_byName.Add(modId, netChannel);
		_channels.Add(netChannel);
		GreetAgain();
		return netChannel;
	}

	internal ulong Member(int index)
	{
		return _members[index];
	}

	internal bool IsMember(ulong player)
	{
		if (_host != 0L)
		{
			return Array.IndexOf(_members, player, 0, _memberCount) >= 0;
		}
		return false;
	}

	internal void NoteSession()
	{
		_sessionChanged = true;
	}

	internal void NotePlayerAdded(ulong player)
	{
		if (player != 0L)
		{
			Take(_removed, ref _removedCount, player);
			if (Array.IndexOf(_added, player, 0, _addedCount) < 0 && _addedCount < _added.Length)
			{
				_added[_addedCount++] = player;
			}
			_sessionChanged = true;
		}
	}

	internal void NotePlayerRemoved(ulong player)
	{
		if (player != 0L)
		{
			Take(_added, ref _addedCount, player);
			if (Array.IndexOf(_removed, player, 0, _removedCount) < 0 && _removedCount < _removed.Length)
			{
				_removed[_removedCount++] = player;
			}
			_sessionChanged = true;
		}
	}

	private static void Take(ulong[] list, ref int count, ulong player)
	{
		int num = Array.IndexOf(list, player, 0, count);
		if (num >= 0)
		{
			list[num] = list[--count];
		}
	}

	private int Apply(int count)
	{
		int num = 0;
		while (num < _removedCount)
		{
			int num2 = Array.IndexOf(_roster, _removed[num], 0, count);
			if (num2 < 0)
			{
				_removed[num] = _removed[--_removedCount];
				continue;
			}
			_roster[num2] = _roster[--count];
			num++;
		}
		int num3 = 0;
		while (num3 < _addedCount)
		{
			if (Array.IndexOf(_roster, _added[num3], 0, count) >= 0)
			{
				_added[num3] = _added[--_addedCount];
				continue;
			}
			if (count < _roster.Length)
			{
				_roster[count++] = _added[num3];
			}
			num3++;
		}
		return count;
	}

	internal void Settle()
	{
		if (!_sessionChanged)
		{
			return;
		}
		_sessionChanged = false;
		ulong host = Transport.Host;
		ulong local = Transport.Local;
		int num = 0;
		if (host == 0L)
		{
			_addedCount = (_removedCount = 0);
		}
		else
		{
			num = Apply(Transport.Others(_roster));
		}
		ulong host2 = _host;
		bool flag = host != 0L && host2 != 0L && local == _local;
		_host = host;
		_local = local;
		for (int i = 0; i < _memberCount; i++)
		{
			if (Array.IndexOf(_roster, _members[i], 0, num) < 0)
			{
				_gone.Add(_members[i]);
			}
		}
		Array.Copy(_roster, _members, num);
		_memberCount = num;
		_greetAgain = true;
		if (!flag)
		{
			_gone.Clear();
			_peers.Clear();
			_bulk.Clear();
			_queuedBytes = 0L;
			_resync.Clear();
			_predicted = false;
			foreach (NetChannel channel in _channels)
			{
				Guard(channel, delegate(NetChannel c)
				{
					c.EndSession();
				});
			}
			if (IsHost)
			{
				Mint(NetWorldReason.Session);
			}
			else if (_world.Number != 0 || host != host2)
			{
				SetWorld(default(NetWorld), observed: false);
			}
			return;
		}
		if (host != host2)
		{
			NoteWorld(NetWorldReason.Host);
		}
		foreach (ulong player in _gone)
		{
			_peers.Remove(player);
			foreach (NetChannel channel2 in _channels)
			{
				Guard(channel2, delegate(NetChannel c)
				{
					c.Forget(player, left: true);
				});
			}
		}
		_gone.Clear();
	}

	private void Guard(NetChannel channel, Action<NetChannel> work)
	{
		try
		{
			work(channel);
		}
		catch (Exception ex)
		{
			Log.For(channel.ModId).ErrorOnce("core-handshake-failed", "ForgeCore's network state of " + channel.ModId + " failed: " + ex);
		}
	}

	internal void NoteWorld(NetWorldReason reason)
	{
		Settle();
		if (_host == 0L)
		{
			return;
		}
		if (IsHost)
		{
			Mint(reason);
		}
		else if (_world.Number != 0)
		{
			if (!_observed && (_world.Reason == reason || (reason == NetWorldReason.Build && _world.Reason == NetWorldReason.Checkpoint)))
			{
				_observed = true;
				return;
			}
			_predicted = true;
			_askedAt = _now;
			SetWorld(Next(reason), observed: true);
		}
	}

	private void Mint(NetWorldReason reason)
	{
		_predicted = false;
		SetWorld(Next(reason), observed: true);
	}

	private NetWorld Next(NetWorldReason reason)
	{
		if (reason != NetWorldReason.Checkpoint || _world.Number == 0)
		{
			return new NetWorld(Math.Max(_highest, _world.Number) + 1, 0, reason);
		}
		return new NetWorld(_world.Number, (ushort)(_world.Checkpoint + 1), reason);
	}

	private void SetWorld(NetWorld next, bool observed)
	{
		NetWorld old = _world;
		_world = next;
		_observed = observed;
		_highest = Math.Max(_highest, next.Number);
		if (IsHost)
		{
			for (int i = 0; i < _memberCount; i++)
			{
				if (_peers.TryGetValue(_members[i], out Peer value) && value.Answered)
				{
					SendWorld(_members[i], next.Reason);
				}
			}
		}
		foreach (NetChannel channel in _channels)
		{
			Guard(channel, delegate(NetChannel c)
			{
				c.OnWorld(old, next);
			});
		}
		try
		{
			this.WorldChanged?.Invoke(next);
		}
		catch (Exception ex)
		{
			_log.ErrorOnce("core-world-handler-failed", "A world-change handler failed: " + ex);
		}
	}

	private void SendWorld(ulong to, NetWorldReason reason)
	{
		byte[] array = new byte[7];
		BitConverter.TryWriteBytes(array.AsSpan(0), _world.Number);
		BitConverter.TryWriteBytes(array.AsSpan(4), _world.Checkpoint);
		array[6] = (byte)reason;
		Send("Forge/world", array, to, NetDelivery.Reliable);
	}

	private void ReceiveWorld(ulong sender, byte[] data)
	{
		if (data.Length != 7 || sender == 0L || sender == _local)
		{
			if (Net.FirstDrop(_log.ModId, "net-body-malformed"))
			{
				Net.NoteDrop(_log.ModId, "net-body-malformed", "a world message of " + data.Length + " bytes");
			}
			return;
		}
		NetWorldReason netWorldReason = (NetWorldReason)data[6];
		if (netWorldReason == NetWorldReason.None)
		{
			if (IsHost && IsMember(sender))
			{
				SendWorld(sender, _world.Reason);
			}
			return;
		}
		if (sender != _host || IsHost)
		{
			if (Net.FirstDrop(_log.ModId, "net-not-host"))
			{
				Net.NoteDrop(_log.ModId, "net-not-host", "a world announced by player " + sender + ", who is not the host");
			}
			return;
		}
		NetWorld netWorld = new NetWorld(BitConverter.ToUInt32(data, 0), BitConverter.ToUInt16(data, 4), netWorldReason);
		_predicted = false;
		if (netWorld.Number == _world.Number && netWorld.Checkpoint == _world.Checkpoint)
		{
			if (_world.Reason != netWorldReason)
			{
				_world = netWorld;
				_observed = false;
			}
		}
		else
		{
			SetWorld(netWorld, observed: false);
		}
	}

	internal bool Accepts(NetScope scope, uint number, ushort checkpoint)
	{
		if (scope != 0)
		{
			if (_world.Number != 0 && number == _world.Number)
			{
				if (scope != NetScope.World)
				{
					return checkpoint == _world.Checkpoint;
				}
				return true;
			}
			return false;
		}
		return true;
	}

	internal void GreetAgain()
	{
		foreach (Peer value in _peers.Values)
		{
			value.Greeted = false;
			value.ReportedSilent = false;
			value.Answered = false;
			value.Retries = 0;
		}
		_greetAgain = true;
	}

	private void Greet(double now)
	{
		_greetAgain = false;
		for (int i = 0; i < _memberCount; i++)
		{
			ulong num = _members[i];
			if (!_peers.TryGetValue(num, out Peer value))
			{
				value = (_peers[num] = new Peer());
			}
			if (!value.Greeted)
			{
				value.Greeted = true;
				value.GreetedAt = now;
				_nextSilent = Math.Min(_nextSilent, now + 10.0);
				SendHello(num, answer: false);
			}
		}
	}

	private void CheckSilent(double now)
	{
		_nextSilent = double.PositiveInfinity;
		foreach (KeyValuePair<ulong, Peer> peer in _peers)
		{
			Peer value = peer.Value;
			if (value.Greeted && !value.ReportedSilent && !value.Answered)
			{
				if (now - value.GreetedAt < 10.0)
				{
					_nextSilent = Math.Min(_nextSilent, value.GreetedAt + 10.0);
				}
				else if (value.Retries < 2)
				{
					value.Retries++;
					value.GreetedAt = now;
					_nextSilent = Math.Min(_nextSilent, now + 10.0);
					SendHello(peer.Key, answer: false);
				}
				else
				{
					value.ReportedSilent = true;
					_gone.Add(peer.Key);
				}
			}
		}
		foreach (ulong player in _gone)
		{
			_log.Error("core-player-silent", "Player " + player + " answered none of ForgeCore's greetings: ForgeCore is missing there or is a build that does not speak this handshake. No Forge mod talks to that player.");
			foreach (NetChannel channel in _channels)
			{
				Guard(channel, delegate(NetChannel c)
				{
					c.Silent(player);
				});
			}
		}
		_gone.Clear();
	}

	private void SendHello(ulong to, bool answer)
	{
		if (IsHost)
		{
			SendWorld(to, _world.Reason);
		}
		using MemoryStream memoryStream = new MemoryStream();
		using (BinaryWriter binaryWriter = new BinaryWriter(memoryStream, Encoding.UTF8, leaveOpen: true))
		{
			binaryWriter.Write((byte)1);
			binaryWriter.Write(answer);
			binaryWriter.Write(_highest);
			binaryWriter.Write((byte)_channels.Count);
			foreach (NetChannel channel in _channels)
			{
				binaryWriter.Write(channel.ModId);
				binaryWriter.Write(channel.Fingerprint());
				binaryWriter.Write(channel.ContentHash);
				binaryWriter.Write(channel.Held);
			}
		}
		Send("Forge/hello", memoryStream.ToArray(), to, NetDelivery.Reliable);
	}

	private void ReceiveHello(ulong sender, byte[] data)
	{
		if (sender == 0L || sender == _local)
		{
			return;
		}
		if (!IsMember(sender))
		{
			NoteUnlisted(sender);
			return;
		}
		if (data.Length == 0 || data[0] != 1)
		{
			Net.Drop("net-hello-version");
			_log.ErrorOnce("net-hello-version", "Player " + sender + " speaks ForgeCore handshake version " + ((data.Length == 0) ? "none" : data[0].ToString()) + ", this build speaks " + (byte)1 + ". No Forge mod talks to that player; both sides need the same ForgeCore.");
			return;
		}
		using BinaryReader binaryReader = new BinaryReader(new MemoryStream(data), Encoding.UTF8);
		binaryReader.ReadByte();
		bool answer = binaryReader.ReadBoolean();
		uint val = binaryReader.ReadUInt32();
		byte b = binaryReader.ReadByte();
		(string, ulong, ulong, bool)[] array = new(string, ulong, ulong, bool)[b];
		for (int i = 0; i < b; i++)
		{
			array[i] = (binaryReader.ReadString(), binaryReader.ReadUInt64(), binaryReader.ReadUInt64(), binaryReader.ReadBoolean());
		}
		_highest = Math.Max(_highest, val);
		if (!_peers.TryGetValue(sender, out Peer value))
		{
			value = (_peers[sender] = new Peer());
		}
		value.Answered = true;
		if (!answer)
		{
			SendHello(sender, answer: true);
			if (!value.Greeted)
			{
				value.Greeted = true;
				value.GreetedAt = _now;
			}
		}
		HashSet<NetChannel> hashSet = new HashSet<NetChannel>();
		(string, ulong, ulong, bool)[] array2 = array;
		for (int j = 0; j < array2.Length; j++)
		{
			var (key, format, content, held) = array2[j];
			if (_byName.TryGetValue(key, out NetChannel value2))
			{
				hashSet.Add(value2);
				Guard(value2, delegate(NetChannel c)
				{
					c.Judge(sender, format, content, held, !answer);
				});
			}
		}
		foreach (NetChannel channel in _channels)
		{
			if (!hashSet.Contains(channel))
			{
				Guard(channel, delegate(NetChannel c)
				{
					c.Silent(sender);
				});
			}
		}
	}

	internal void SendFormats(ulong to, byte[] data)
	{
		Send("Forge/formats", data, to, NetDelivery.Reliable);
	}

	private void ReceiveFormats(ulong sender, byte[] data)
	{
		string modId;
		byte[] detail;
		List<NetFormat.Entry> list = NetFormat.Read(data, out modId, out detail);
		if (list == null || !_byName.TryGetValue(modId, out NetChannel value))
		{
			Net.Drop("net-formats-unreadable");
			_log.ErrorOnce("net-formats-unreadable", "Player " + sender + " sent an unreadable message format list.");
		}
		else
		{
			value.ReceiveFormats(sender, list, detail);
		}
	}

	internal void NoteUnlisted(ulong player)
	{
		if (_unlisted == 0L)
		{
			_unlisted = player;
			_unlistedSince = double.NaN;
		}
	}

	private void CheckUnlisted(double now)
	{
		if (double.IsNaN(_unlistedSince))
		{
			_unlistedSince = now;
		}
		if (IsMember(_unlisted))
		{
			_unlisted = 0uL;
		}
		else if (!(now - _unlistedSince < 5.0))
		{
			_log.ErrorOnce("core-player-sent-data-but-session-never", "Player " + _unlisted + " sent Forge data but the session never listed them within " + 5.0 + " s; it was dropped.");
			_unlisted = 0uL;
		}
	}

	internal void Send(string name, byte[] data, ulong to, NetDelivery delivery)
	{
		Transport.Send(name, data, to, delivery);
		Net.CountSent(data.Length, delivery);
		if (delivery == NetDelivery.Reliable)
		{
			_tokens = Math.Max(-32768.0, _tokens - (double)data.Length);
		}
	}

	internal void Enqueue(NetChannel.Route route, ulong to, byte[] head, byte[] body)
	{
		if (_queuedBytes != 0L && _queuedBytes + body.Length > 4194304)
		{
			if (Net.FirstDrop(route.ModId, "net-bulk-void"))
			{
				Net.NoteDrop(route.ModId, "net-bulk-void", "message '" + route.Name + "' of " + body.Length + " bytes to player " + to + " found the send queue full (" + _queuedBytes + " bytes waiting)" + ((route.Owner != null) ? "; its state is sent again once the queue empties" : "; it is lost"));
			}
			if (route.Owner != null && !_resync.Contains((route.Owner, to)))
			{
				_resync.Add((route.Owner, to));
			}
		}
		else
		{
			route.Queued++;
			_queuedBytes += body.Length;
			_bulk.Add(new Bulk
			{
				Route = route,
				To = to,
				Head = head,
				Body = body,
				Stamp = _world
			});
		}
	}

	internal bool Waiting(NetChannel.Route route, ulong to)
	{
		foreach (Bulk item in _bulk)
		{
			if (item.To == to && item.Route == route)
			{
				return true;
			}
		}
		return false;
	}

	private void Done(int index)
	{
		Bulk bulk = _bulk[index];
		_bulk.RemoveAt(index);
		bulk.Route.Queued--;
		_queuedBytes -= bulk.Body.Length;
	}

	private int NextBulk()
	{
		int count = _bulk.Count;
		for (int i = 0; i < count; i++)
		{
			int num = (_bulkTurn + i) % count;
			ulong to = _bulk[num].To;
			bool flag = true;
			for (int j = 0; j < num && flag; j++)
			{
				flag = _bulk[j].To != to;
			}
			if (flag)
			{
				return num;
			}
		}
		return 0;
	}

	private void DrainBulk()
	{
		while (_bulk.Count != 0 && _tokens > 0.0)
		{
			int num = NextBulk();
			Bulk bulk = _bulk[num];
			_bulkTurn = num;
			NetScope scope = bulk.Route.Scope;
			if (!IsMember(bulk.To) || (scope != 0 && (bulk.Stamp.Number != _world.Number || (scope == NetScope.Checkpoint && bulk.Stamp.Checkpoint != _world.Checkpoint))))
			{
				Done(num);
				Net.Drop("net-bulk-void");
				continue;
			}
			int num2 = Math.Min(1024, bulk.Body.Length - bulk.Offset);
			bool flag = bulk.Offset == 0;
			bool flag2 = flag && num2 == bulk.Body.Length;
			byte[] array = new byte[bulk.Head.Length + ((!flag || flag2) ? 1 : 5) + num2];
			bulk.Head.CopyTo(array, 0);
			int num3 = bulk.Head.Length;
			array[num3++] = (byte)((!flag2) ? (flag ? 1 : 2) : 0);
			if (flag && !flag2)
			{
				BitConverter.TryWriteBytes(array.AsSpan(num3), bulk.Body.Length);
				num3 += 4;
			}
			Array.Copy(bulk.Body, bulk.Offset, array, num3, num2);
			Send(bulk.Route.Event, array, bulk.To, NetDelivery.Reliable);
			bulk.Offset += num2;
			if (bulk.Offset < bulk.Body.Length)
			{
				_bulkTurn = num + 1;
			}
			else
			{
				Done(num);
			}
		}
		if (_resync.Count == 0 || _queuedBytes > 2097152)
		{
			return;
		}
		_resyncing.AddRange(_resync);
		_resync.Clear();
		foreach (var (part, player) in _resyncing)
		{
			if (IsMember(player))
			{
				try
				{
					part.Sync(player);
				}
				catch (Exception ex)
				{
					_log.ErrorOnce("core-handshake-failed", "ForgeCore's network state failed to send again after a full send queue: " + ex);
				}
			}
		}
		_resyncing.Clear();
	}

	private void Refill(double now)
	{
		if (!double.IsNaN(_budgetAt) && now > _budgetAt)
		{
			_tokens = Math.Min(32768.0, _tokens + (now - _budgetAt) * 983040.0);
		}
		_budgetAt = now;
	}

	internal void Tick(double now)
	{
		_now = now;
		Refill(now);
		if (_channels.Count == 0)
		{
			return;
		}
		Settle();
		if (_host == 0L)
		{
			return;
		}
		if (_unlisted != 0L)
		{
			CheckUnlisted(now);
		}
		if (_greetAgain)
		{
			Greet(now);
		}
		if (now >= _nextSilent)
		{
			CheckSilent(now);
		}
		if (_predicted && now - _askedAt >= 2.0)
		{
			_askedAt = now;
			Send("Forge/world", new byte[7], _host, NetDelivery.Reliable);
		}
		foreach (NetChannel channel in _channels)
		{
			Guard(channel, delegate(NetChannel c)
			{
				c.Tick();
			});
		}
		DrainBulk();
	}
}
