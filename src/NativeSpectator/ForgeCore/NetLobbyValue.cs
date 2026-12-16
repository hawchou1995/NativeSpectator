using System;
using System.Collections.Generic;

namespace ForgeCore;

public sealed class NetLobbyValue : NetChannel.IPart
{
	private const int HeadBytes = 7;

	private readonly NetChannel _channel;

	private readonly NetScope _scope;

	private readonly NetChannel.Route _route;

	private readonly Dictionary<ulong, (byte[] Value, int Version, float Arrived)> _values = new Dictionary<ulong, (byte[], int, float)>();

	private readonly Dictionary<ulong, (byte[] Framed, float Arrived)> _waiting = new Dictionary<ulong, (byte[], float)>();

	private readonly List<ulong> _players = new List<ulong>(4);

	private int _nextVersion;

	private bool _shown;

	internal Func<byte[]>? Fresh;

	public string Name { get; }

	public byte[]? Local { get; private set; }

	public int LocalVersion { get; private set; }

	public event Action<ulong>? Changed;

	internal NetLobbyValue(NetChannel channel, string name, NetScope scope, string layout)
	{
		_channel = channel;
		_scope = scope;
		Name = name;
		_route = channel.Claim(name, NetDelivery.Reliable, NetScope.Session, chunked: true, 65543, "row:" + scope.ToString() + ":" + layout, Receive, this);
		channel.Add(this);
	}

	public void Set(byte[]? value)
	{
		bool num;
		if (value != null)
		{
			if (Local == null)
			{
				goto IL_0032;
			}
			num = value.AsSpan().SequenceEqual(Local);
		}
		else
		{
			num = Local == null;
		}
		if (num)
		{
			return;
		}
		goto IL_0032;
		IL_0032:
		Keep((value == null) ? null : ((byte[])value.Clone()));
	}

	internal void Keep(byte[]? owned)
	{
		Local = owned;
		LocalVersion = ((Local != null) ? (++_nextVersion) : 0);
		Send(0uL, Local);
	}

	public bool TryGet(ulong player, out byte[] value)
	{
		if (_values.TryGetValue(player, out (byte[], int, float) value2))
		{
			(value, _, _) = value2;
			return true;
		}
		value = Array.Empty<byte>();
		return false;
	}

	public int VersionOf(ulong player)
	{
		if (!_values.TryGetValue(player, out (byte[], int, float) value))
		{
			return 0;
		}
		return value.Item2;
	}

	internal float ArrivedAt(ulong player)
	{
		if (!_values.TryGetValue(player, out (byte[], int, float) value))
		{
			return 0f;
		}
		return value.Item3;
	}

	private void Send(ulong to)
	{
		Send(to, (Local == null) ? null : ((Fresh != null) ? Fresh() : Local));
	}

	private void Send(ulong to, byte[]? value)
	{
		NetWorld world = _channel.Node.World;
		byte[] array = new byte[7 + ((value != null) ? value.Length : 0)];
		BitConverter.TryWriteBytes(array.AsSpan(0), world.Number);
		BitConverter.TryWriteBytes(array.AsSpan(4), world.Checkpoint);
		array[6] = ((value != null) ? ((byte)1) : ((byte)0));
		value?.CopyTo(array, 7);
		if (value != null)
		{
			_shown = true;
		}
		_channel.Send(_route, array, to, 0uL);
	}

	private void Receive(ulong sender, byte[] data, int at)
	{
		Span<byte> span = data.AsSpan(at);
		if (span.Length < 7 || span[6] > 1 || (span[6] == 0 && span.Length != 7))
		{
			Net.Drop("net-lobby-malformed");
			_channel.Logger.ErrorOnce("net-lobby-malformed", "A malformed " + _channel.ModId + " value '" + Name + "' from player " + sender + " was ignored.");
		}
		else
		{
			float num = _channel.Node.Clock();
			if (!Current(span))
			{
				_waiting[sender] = (span.ToArray(), num);
				return;
			}
			_waiting.Remove(sender);
			Apply(sender, span, num);
		}
	}

	private bool Current(ReadOnlySpan<byte> framed)
	{
		return _channel.Node.Accepts(_scope, BitConverter.ToUInt32(framed), BitConverter.ToUInt16(framed.Slice(4)));
	}

	private void Apply(ulong sender, ReadOnlySpan<byte> framed, float arrived)
	{
		if (framed[6] == 0)
		{
			Drop(sender);
			return;
		}
		ReadOnlySpan<byte> span = framed.Slice(7);
		if (!_values.TryGetValue(sender, out (byte[], int, float) value) || !span.SequenceEqual(value.Item1))
		{
			_values[sender] = (span.ToArray(), ++_nextVersion, arrived);
			Raise(sender);
		}
	}

	private void Drop(ulong player)
	{
		if (_values.Remove(player))
		{
			Raise(player);
		}
	}

	private void DropOthers()
	{
		if (_values.Count == 0)
		{
			return;
		}
		_players.AddRange(_values.Keys);
		_values.Clear();
		foreach (ulong player in _players)
		{
			Raise(player);
		}
		_players.Clear();
	}

	private void Raise(ulong player)
	{
		try
		{
			this.Changed?.Invoke(player);
		}
		catch (Exception ex)
		{
			_channel.Logger.ErrorOnce("core-lobby-value-handler-failed", "A " + _channel.ModId + " value '" + Name + "' handler failed: " + ex);
		}
	}

	void NetChannel.IPart.EndSession()
	{
		_waiting.Clear();
		_shown = false;
		DropOthers();
	}

	void NetChannel.IPart.Forget(ulong player)
	{
		_waiting.Remove(player);
		Drop(player);
	}

	void NetChannel.IPart.OnWorld(NetWorld old, NetWorld next)
	{
		if (_scope == NetScope.Session || (next.Number == old.Number && (_scope == NetScope.World || next.Checkpoint == old.Checkpoint)))
		{
			return;
		}
		DropOthers();
		_shown = false;
		if (next.Reason == NetWorldReason.Host)
		{
			if (Local != null)
			{
				Send(0uL);
			}
		}
		else
		{
			Local = null;
			LocalVersion = 0;
		}
		if (_waiting.Count == 0)
		{
			return;
		}
		_players.AddRange(_waiting.Keys);
		foreach (ulong player in _players)
		{
			var (array, arrived) = _waiting[player];
			if (Current(array))
			{
				_waiting.Remove(player);
				Apply(player, array, arrived);
			}
		}
		_players.Clear();
	}

	void NetChannel.IPart.Sync(ulong player)
	{
		if (Local != null || _shown)
		{
			Send(player);
		}
	}

	void NetChannel.IPart.Tick()
	{
	}
}
