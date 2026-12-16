using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ForgeCore;

public sealed class NetChannel
{
	internal sealed class Route
	{
		internal string Name = "";

		internal string Event = "";

		internal NetDelivery Delivery;

		internal NetScope Scope;

		internal bool Chunked;

		internal int MaxBytes;

		internal int Queued;

		internal uint Sequence;

		internal Dictionary<ulong, uint>? Last;

		internal Dictionary<ulong, (byte[] Data, int Filled)>? Partial;

		internal Action<ulong, byte[], int> Handle;

		internal IPart? Owner;

		internal string ModId = "";
	}

	internal interface IPart
	{
		void EndSession();

		void Forget(ulong player);

		void OnWorld(NetWorld old, NetWorld next);

		void Sync(ulong player);

		void Tick();
	}

	private sealed class PeerInfo
	{
		internal PeerState State;

		internal bool Silent;

		internal bool ContentDiffers;

		internal bool Reported;

		internal ulong RefusedFormat;

		internal ulong RefusedContent;

		internal List<NetFormat.Entry>? There;

		internal byte[]? ThereDetail;
	}

	internal const byte PartWhole = 0;

	internal const byte PartFirst = 1;

	internal const byte PartNext = 2;

	public const int DefaultMaxBytes = 65536;

	private readonly NetNode _node;

	private readonly ModLog _log;

	private readonly Dictionary<ulong, PeerInfo> _peers = new Dictionary<ulong, PeerInfo>();

	private readonly HashSet<string> _names = new HashSet<string>(StringComparer.Ordinal);

	private readonly List<Route> _routes = new List<Route>();

	private readonly List<NetFormat.Entry> _entries = new List<NetFormat.Entry>();

	private readonly List<IPart> _parts = new List<IPart>();

	private readonly NetLobbyValue _readyRow;

	private static readonly byte[] One = new byte[1] { 1 };

	private ulong _format;

	private bool _formatDirty = true;

	private bool _held;

	private bool _ready;

	private string _content = "";

	private bool _anyPeer;

	public string ModId { get; }

	internal NetNode Node => _node;

	internal ModLog Logger => _log;

	public string Format => Fingerprint().ToString("x16", CultureInfo.InvariantCulture);

	public string Content
	{
		get
		{
			return _content;
		}
		set
		{
			if (!(_content == (value ?? "")) || _held)
			{
				_content = value ?? "";
				_held = false;
				AskAgain();
			}
		}
	}

	public byte[]? ContentDetail { get; set; }

	public bool IsHost => _node.IsHost;

	public bool AnyPeer => _anyPeer;

	internal ulong ContentHash => Fnv.Hash64(_content);

	internal bool Held => _held;

	public bool Ready
	{
		get
		{
			return _ready;
		}
		set
		{
			if (_ready != value)
			{
				_ready = value;
				_readyRow.Set(value ? One : null);
			}
		}
	}

	public bool HostReady
	{
		get
		{
			byte[] value;
			if (!_node.IsHost)
			{
				return _readyRow.TryGet(_node.Host, out value);
			}
			return _ready;
		}
	}

	internal ulong HostPeer
	{
		get
		{
			if (_node.IsHost || !Compatible(_node.Host))
			{
				return 0uL;
			}
			return _node.Host;
		}
	}

	public event Action<ulong, string>? Refused;

	public event Action<ulong>? PeerSynced;

	public event Action<ulong>? PeerSilent;

	internal NetChannel(NetNode node, string modId)
	{
		_node = node;
		ModId = modId;
		_log = Log.For(modId);
		_readyRow = Row("~ready", NetScope.World);
	}

	public void HoldContent()
	{
		if (!_held)
		{
			_held = true;
			AskAgain();
		}
	}

	public byte[]? ContentDetailOf(ulong player)
	{
		if (!_peers.TryGetValue(player, out PeerInfo value))
		{
			return null;
		}
		return value.ThereDetail;
	}

	public bool FormatDiffers(ulong player)
	{
		if (_peers.TryGetValue(player, out PeerInfo value) && value.State == PeerState.Refused)
		{
			return value.RefusedFormat != Fingerprint();
		}
		return false;
	}

	public PeerState State(ulong player)
	{
		if (!_peers.TryGetValue(player, out PeerInfo value))
		{
			return PeerState.Unknown;
		}
		return value.State;
	}

	private void RefreshAnyPeer()
	{
		_anyPeer = false;
		foreach (ulong key in _peers.Keys)
		{
			if (Compatible(key))
			{
				_anyPeer = true;
				break;
			}
		}
	}

	public bool FromHost(ulong sender)
	{
		if (!_node.IsHost && _node.Host != 0L)
		{
			return _node.Host == sender;
		}
		return false;
	}

	public bool IsPlayer(ulong lookup)
	{
		return _node.Transport.IsHuman(lookup);
	}

	internal ulong Fingerprint()
	{
		if (_formatDirty)
		{
			_format = NetFormat.Fingerprint(_entries);
			_formatDirty = false;
		}
		return _format;
	}

	internal bool Compatible(ulong player)
	{
		if (_peers.TryGetValue(player, out PeerInfo value) && value.State == PeerState.Compatible)
		{
			return _node.IsMember(player);
		}
		return false;
	}

	private void AskAgain()
	{
		foreach (PeerInfo value in _peers.Values)
		{
			value.State = PeerState.Unknown;
			value.Silent = (value.Reported = false);
			value.RefusedFormat = (value.RefusedContent = 0uL);
			value.There = null;
			value.ThereDetail = null;
		}
		RefreshAnyPeer();
		_node.GreetAgain();
	}

	private PeerInfo Info(ulong player)
	{
		if (!_peers.TryGetValue(player, out PeerInfo value))
		{
			value = (_peers[player] = new PeerInfo());
		}
		return value;
	}

	internal void Judge(ulong sender, ulong format, ulong content, bool held, bool greeting)
	{
		PeerInfo peerInfo = Info(sender);
		if (_held || held)
		{
			if (peerInfo.State == PeerState.Compatible)
			{
				ForgetState(sender);
			}
			peerInfo.State = PeerState.Unknown;
			RefreshAnyPeer();
			if (held)
			{
				peerInfo.RefusedFormat = (peerInfo.RefusedContent = 0uL);
				peerInfo.Reported = false;
				peerInfo.There = null;
				peerInfo.ThereDetail = null;
			}
			return;
		}
		bool flag = format == Fingerprint();
		bool flag2 = content == ContentHash;
		if (flag && flag2)
		{
			if (peerInfo.State == PeerState.Compatible && !greeting)
			{
				return;
			}
			peerInfo.State = PeerState.Compatible;
			RefreshAnyPeer();
			foreach (IPart part in _parts)
			{
				part.Sync(sender);
			}
			Raise(this.PeerSynced, sender);
			return;
		}
		if (peerInfo.State == PeerState.Compatible)
		{
			ForgetState(sender);
		}
		peerInfo.State = PeerState.Refused;
		RefreshAnyPeer();
		if (peerInfo.RefusedFormat != format || peerInfo.RefusedContent != content)
		{
			peerInfo.RefusedFormat = format;
			peerInfo.RefusedContent = content;
			peerInfo.ContentDiffers = !flag2;
			peerInfo.Reported = false;
			peerInfo.There = null;
			peerInfo.ThereDetail = null;
			if (flag && ContentDetail == null)
			{
				peerInfo.Reported = true;
				Refuse(sender, "same message formats but different content");
			}
			else
			{
				_node.SendFormats(sender, NetFormat.Write(ModId, _entries, ContentDetail));
			}
		}
	}

	internal void ReceiveFormats(ulong sender, List<NetFormat.Entry> there, byte[] detail)
	{
		PeerInfo peerInfo = Info(sender);
		peerInfo.There = there;
		peerInfo.ThereDetail = detail;
		if (!peerInfo.Reported && peerInfo.State == PeerState.Refused)
		{
			peerInfo.Reported = true;
			if (peerInfo.RefusedFormat == Fingerprint())
			{
				Refuse(sender, "same message formats but different content");
				return;
			}
			string text = NetFormat.Differences(_entries, there);
			Refuse(sender, "message formats differ (" + ((text.Length == 0) ? "no per-message difference found" : text) + ")" + (peerInfo.ContentDiffers ? " and content differs" : ""));
		}
	}

	private void Refuse(ulong sender, string reason)
	{
		_log.Error("core-player-refused-messages-from-that-player", "Player " + sender + " refused for " + ModId + ": " + reason + ". Nothing of " + ModId + " travels between the two; the other Forge mods are judged on their own.");
		try
		{
			this.Refused?.Invoke(sender, reason);
		}
		catch (Exception ex)
		{
			_log.Error("core-refusal-handler-failed", "A " + ModId + " refusal handler failed: " + ex);
		}
	}

	internal void Silent(ulong player)
	{
		PeerInfo peerInfo = Info(player);
		if (!peerInfo.Silent)
		{
			peerInfo.Silent = true;
			Raise(this.PeerSilent, player);
		}
	}

	private void Raise(Action<ulong>? handlers, ulong player)
	{
		try
		{
			handlers?.Invoke(player);
		}
		catch (Exception ex)
		{
			_log.ErrorOnce("core-peer-handler-failed", "A " + ModId + " peer handler failed: " + ex);
		}
	}

	internal void EndSession()
	{
		_peers.Clear();
		_anyPeer = false;
		_ready = false;
		foreach (Route route in _routes)
		{
			route.Last?.Clear();
			route.Partial?.Clear();
			route.Queued = 0;
		}
		foreach (IPart part in _parts)
		{
			part.EndSession();
		}
	}

	internal void Forget(ulong player, bool left)
	{
		ForgetState(player);
		if (left)
		{
			_peers.Remove(player);
			RefreshAnyPeer();
		}
	}

	private void ForgetState(ulong player)
	{
		foreach (Route route in _routes)
		{
			route.Last?.Remove(player);
			route.Partial?.Remove(player);
		}
		foreach (IPart part in _parts)
		{
			part.Forget(player);
		}
	}

	internal void OnWorld(NetWorld old, NetWorld next)
	{
		if (next.Number != old.Number && next.Reason != NetWorldReason.Host)
		{
			_ready = false;
		}
		foreach (Route route in _routes)
		{
			if (route.Scope != 0)
			{
				route.Partial?.Clear();
			}
		}
		foreach (IPart part in _parts)
		{
			part.OnWorld(old, next);
		}
	}

	internal void Tick()
	{
		foreach (IPart part in _parts)
		{
			part.Tick();
		}
	}

	internal void Add(IPart part)
	{
		_parts.Add(part);
	}

	public bool PeerReady(ulong player)
	{
		byte[] value;
		if (State(player) == PeerState.Compatible)
		{
			return _readyRow.TryGet(player, out value);
		}
		return false;
	}

	internal Route Claim(string name, NetDelivery delivery, NetScope scope, bool chunked, int maxBytes, string layout, Action<ulong, byte[], int> handle, IPart? owner = null)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			throw new ArgumentException("Name the message.", "name");
		}
		if (!_names.Add(name))
		{
			throw new InvalidOperationException(ModId + " already registered message " + name + ".");
		}
		Route route = new Route
		{
			Name = name,
			Event = ModId + "/" + name,
			Delivery = delivery,
			Scope = scope,
			Chunked = chunked,
			MaxBytes = maxBytes,
			Handle = handle,
			Owner = owner,
			ModId = ModId
		};
		_routes.Add(route);
		_entries.Add(new NetFormat.Entry(name, delivery, Fnv.Hash64(layout)));
		_formatDirty = true;
		AskAgain();
		_node.Transport.Register(route.Event, delegate(ulong sender, byte[] data)
		{
			Arrive(route, sender, data);
		});
		return route;
	}

	public NetEvent<T> Event<T>(string name, Action<ulong, T> handler, NetDelivery delivery = NetDelivery.Reliable) where T : unmanaged
	{
		string name2 = name;
		Action<ulong, T> handler2 = handler;
		if (handler2 == null)
		{
			throw new ArgumentNullException("handler");
		}
		int size = Unsafe.SizeOf<T>();
		Route route = Claim(name2, delivery, NetScope.Checkpoint, chunked: false, size, "event:" + NetFormat.LayoutOf<T>(), delegate(ulong sender, byte[] data, int at)
		{
			if (data.Length - at != size)
			{
				if (Net.FirstDrop(ModId, "net-body-malformed"))
				{
					Net.NoteDrop(ModId, "net-body-malformed", "message '" + name2 + "' came with " + (data.Length - at) + " bytes instead of " + size);
				}
			}
			else
			{
				handler2(sender, MemoryMarshal.Read<T>(data.AsSpan(at)));
			}
		});
		return new NetEvent<T>(this, route);
	}

	public NetBytes Bytes(string name, int version, Action<ulong, byte[]> handler, NetDelivery delivery = NetDelivery.Reliable, int maxBytes = 65536)
	{
		Action<ulong, byte[]> handler2 = handler;
		if (handler2 == null)
		{
			throw new ArgumentNullException("handler");
		}
		bool flag = delivery == NetDelivery.Lossy;
		Route route = Claim(name, delivery, NetScope.Checkpoint, !flag, flag ? Math.Min(maxBytes, 1024) : maxBytes, "bytes:" + NetFormat.Bytes(version), delegate(ulong sender, byte[] data, int at)
		{
			handler2(sender, (at == 0) ? data : data.AsSpan(at).ToArray());
		});
		return new NetBytes(this, route);
	}

	public NetRequest Request(string name, int version, Action<NetAsk> serve, int maxBytes = 65536)
	{
		return new NetRequest(this, name, version, serve, maxBytes);
	}

	public NetTable<TKey, TRow> Table<TKey, TRow>(string name) where TKey : unmanaged, IEquatable<TKey> where TRow : unmanaged
	{
		return new NetTable<TKey, TRow>(this, name);
	}

	public NetByteTable<TKey> Table<TKey>(string name, int version, int maxBytes = 1048576) where TKey : unmanaged, IEquatable<TKey>
	{
		return new NetByteTable<TKey>(this, name, -1, maxBytes, NetFormat.Bytes(version));
	}

	public NetLobbyValue Lobby(string name)
	{
		return Row("lobby/" + name, NetScope.Session);
	}

	public NetManifest Manifest(string name)
	{
		return new NetManifest(Lobby("manifest/" + name), ModId, _log);
	}

	public PlayerStateSlot<T> PlayerState<T>(string name) where T : unmanaged
	{
		return new PlayerStateSlot<T>(Row("state/" + name, NetScope.Checkpoint, "state:" + NetFormat.LayoutOf<T>()), _node, _log);
	}

	public NetCheckpointCopy CheckpointCopy(string name, int version, int maxBytes = 1048576)
	{
		return new NetCheckpointCopy(this, name, version, maxBytes);
	}

	private NetLobbyValue Row(string name, NetScope scope, string layout = "row")
	{
		return new NetLobbyValue(this, name, scope, layout);
	}

	private static int HeadSize(Route route)
	{
		return ((route.Scope != 0) ? ((route.Scope == NetScope.World) ? 4 : 6) : 0) + ((route.Delivery == NetDelivery.Lossy) ? 4 : 0);
	}

	private void WriteHead(Route route, Span<byte> head)
	{
		int start = 0;
		NetWorld world = _node.World;
		if (route.Scope != 0)
		{
			BitConverter.TryWriteBytes(head, world.Number);
			start = 4;
		}
		if (route.Scope == NetScope.Checkpoint)
		{
			BitConverter.TryWriteBytes(head.Slice(4), world.Checkpoint);
			start = 6;
		}
		if (route.Delivery == NetDelivery.Lossy)
		{
			BitConverter.TryWriteBytes(head.Slice(start), ++route.Sequence);
		}
	}

	internal void Send(Route route, ReadOnlySpan<byte> body, ulong to, ulong except = 0uL)
	{
		Send(route, body, null, to, except);
	}

	internal void SendOwned(Route route, byte[] body, ulong to)
	{
		Send(route, body, body, to, 0uL);
	}

	private void Send(Route route, ReadOnlySpan<byte> body, byte[]? owned, ulong to, ulong except)
	{
		if (_node.Host == 0L)
		{
			return;
		}
		if (body.Length > route.MaxBytes)
		{
			throw new ArgumentException(ModId + " message " + route.Name + " takes at most " + route.MaxBytes + " bytes, not " + body.Length + ".");
		}
		int num = HeadSize(route);
		if (to != 0L && !Compatible(to))
		{
			return;
		}
		bool flag = route.Chunked && route.Queued != 0;
		if (route.Chunked && (flag || body.Length > 1024))
		{
			bool flag2 = body.Length > 1024;
			byte[] array = null;
			byte[] body2 = null;
			bool flag3 = false;
			for (int i = ((to != 0L) ? (-1) : 0); i < ((to == 0L) ? _node.MemberCount : 0); i++)
			{
				ulong num2 = ((to != 0L) ? to : _node.Member(i));
				if (to == 0L && (num2 == except || !Compatible(num2)))
				{
					continue;
				}
				if (!flag2 && !_node.Waiting(route, num2))
				{
					flag3 = true;
					continue;
				}
				if (array == null)
				{
					array = new byte[num];
					WriteHead(route, array);
					body2 = owned ?? body.ToArray();
				}
				_node.Enqueue(route, num2, array, body2);
			}
			if (!flag3)
			{
				return;
			}
		}
		byte[] array2 = new byte[num + (route.Chunked ? 1 : 0) + body.Length];
		WriteHead(route, array2);
		if (route.Chunked)
		{
			array2[num++] = 0;
		}
		body.CopyTo(array2.AsSpan(num));
		if (to != 0L)
		{
			_node.Send(route.Event, array2, to, route.Delivery);
			return;
		}
		for (int j = 0; j < _node.MemberCount; j++)
		{
			ulong num3 = _node.Member(j);
			if (num3 != except && Compatible(num3) && (!flag || !_node.Waiting(route, num3)))
			{
				_node.Send(route.Event, array2, num3, route.Delivery);
			}
		}
	}

	private void Arrive(Route route, ulong sender, byte[] data)
	{
		try
		{
			_node.Settle();
			if (sender == 0L || sender == _node.Local || data == null)
			{
				return;
			}
			if (!_node.IsMember(sender))
			{
				_node.NoteUnlisted(sender);
				Net.Drop("net-peer-unverified");
				return;
			}
			PeerState peerState = State(sender);
			if (peerState != PeerState.Compatible)
			{
				string code = ((peerState == PeerState.Refused) ? "net-peer-refused" : "net-peer-unverified");
				if (Net.FirstDrop(ModId, code))
				{
					Net.NoteDrop(ModId, code, "message '" + route.Name + "' from player " + sender + " arrived while that player's copy of " + ModId + " is " + ((peerState == PeerState.Refused) ? "refused" : "not yet judged the same as this one"));
				}
				return;
			}
			int num = HeadSize(route);
			if (data.Length < num + (route.Chunked ? 1 : 0))
			{
				Malformed(route, sender, data.Length);
				return;
			}
			if (route.Scope != 0)
			{
				uint number = BitConverter.ToUInt32(data, 0);
				ushort checkpoint = (ushort)((route.Scope == NetScope.Checkpoint) ? BitConverter.ToUInt16(data, 4) : 0);
				if (!_node.Accepts(route.Scope, number, checkpoint))
				{
					route.Partial?.Remove(sender);
					NetWorld world = _node.World;
					if (Net.FirstDrop(ModId, "net-stale-world"))
					{
						Net.NoteDrop(ModId, "net-stale-world", "message '" + route.Name + "' from player " + sender + " was stamped world " + number + "." + checkpoint + " while this player is in " + world.Number + "." + world.Checkpoint);
					}
					return;
				}
			}
			if (route.Delivery == NetDelivery.Lossy)
			{
				uint num2 = BitConverter.ToUInt32(data, num - 4);
				if (route.Last == null)
				{
					route.Last = new Dictionary<ulong, uint>();
				}
				if (route.Last.TryGetValue(sender, out var value) && num2 <= value)
				{
					if (Net.FirstDrop(ModId, "net-out-of-order"))
					{
						Net.NoteDrop(ModId, "net-out-of-order", "message '" + route.Name + "' from player " + sender + " arrived after a newer one");
					}
					return;
				}
				route.Last[sender] = num2;
			}
			if (route.Chunked)
			{
				byte b = data[num++];
				if (b != 0)
				{
					byte[] array = Assemble(route, sender, data, num, b);
					if (array == null)
					{
						return;
					}
					data = array;
					num = 0;
				}
			}
			if (data.Length - num > route.MaxBytes)
			{
				Oversized(route, sender);
			}
			else
			{
				route.Handle(sender, data, num);
			}
		}
		catch (Exception ex)
		{
			_log.ErrorOnce("core-message-handler-failed", "A " + ModId + " message handler failed: " + ex);
		}
	}

	private byte[]? Assemble(Route route, ulong sender, byte[] data, int at, byte kind)
	{
		if (route.Partial == null)
		{
			route.Partial = new Dictionary<ulong, (byte[], int)>();
		}
		if (kind == 1)
		{
			if (data.Length < at + 4)
			{
				Malformed(route, sender, data.Length);
				return null;
			}
			int num = BitConverter.ToInt32(data, at);
			at += 4;
			if (num <= 0 || num > route.MaxBytes)
			{
				Oversized(route, sender);
				return null;
			}
			route.Partial[sender] = (new byte[num], 0);
		}
		else if (kind != 2 || !route.Partial.ContainsKey(sender))
		{
			if (Net.FirstDrop(ModId, "net-chunk-orphan"))
			{
				Net.NoteDrop(ModId, "net-chunk-orphan", "a part of message '" + route.Name + "' from player " + sender + " had no beginning");
			}
			return null;
		}
		(byte[] Data, int Filled) tuple = route.Partial[sender];
		byte[] item = tuple.Data;
		int item2 = tuple.Filled;
		int num2 = data.Length - at;
		if (num2 > item.Length - item2)
		{
			route.Partial.Remove(sender);
			Malformed(route, sender, data.Length);
			return null;
		}
		Array.Copy(data, at, item, item2, num2);
		item2 += num2;
		if (item2 < item.Length)
		{
			route.Partial[sender] = (item, item2);
			return null;
		}
		route.Partial.Remove(sender);
		return item;
	}

	internal void Malformed(Route route, ulong sender, int bytes)
	{
		if (Net.FirstDrop(ModId, "net-body-malformed"))
		{
			Net.NoteDrop(ModId, "net-body-malformed", "message '" + route.Name + "' from player " + sender + " came with " + bytes + " bytes that do not fit it");
		}
	}

	private void Oversized(Route route, ulong sender)
	{
		if (Net.FirstDrop(ModId, "net-body-oversized"))
		{
			Net.NoteDrop(ModId, "net-body-oversized", "message '" + route.Name + "' from player " + sender + " was larger than the " + route.MaxBytes + " bytes it takes");
		}
	}
}
