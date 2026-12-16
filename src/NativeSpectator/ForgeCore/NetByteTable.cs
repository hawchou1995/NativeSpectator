using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ForgeCore;

public sealed class NetByteTable<TKey> : NetChannel.IPart where TKey : unmanaged, IEquatable<TKey>
{
	private const byte Delta = 0;

	private const byte Snapshot = 1;

	private const byte Resync = 2;

	private const double AskSeconds = 2.0;

	private static readonly int KeyBytes = Unsafe.SizeOf<TKey>();

	private readonly NetChannel _channel;

	private readonly NetChannel.Route _route;

	private readonly int _rowBytes;

	private readonly Dictionary<TKey, byte[]> _rows = new Dictionary<TKey, byte[]>();

	private readonly HashSet<TKey> _dirty = new HashSet<TKey>();

	private readonly HashSet<ulong> _owed = new HashSet<ulong>();

	private readonly List<TKey> _keys = new List<TKey>();

	private readonly List<TKey> _sending = new List<TKey>();

	private uint _revision;

	private bool _have;

	private double _askedAt;

	public IReadOnlyDictionary<TKey, byte[]> Rows => _rows;

	public event Action<TKey, byte[]?>? Changed;

	internal NetByteTable(NetChannel channel, string name, int rowBytes, int maxBytes, string rowLayout)
	{
		_channel = channel;
		_rowBytes = rowBytes;
		_route = channel.Claim(name, NetDelivery.Reliable, NetScope.Checkpoint, chunked: true, maxBytes, "table:" + NetFormat.LayoutOf<TKey>() + rowLayout, Receive, this);
		channel.Add(this);
	}

	public bool TryGet(TKey key, out byte[] row)
	{
		return _rows.TryGetValue(key, out row);
	}

	public void Set(TKey key, ReadOnlySpan<byte> row)
	{
		RequireHost();
		if (_rowBytes >= 0 && row.Length != _rowBytes)
		{
			throw new ArgumentException("A row of " + _channel.ModId + "'s table " + _route.Name + " is " + _rowBytes + " bytes, not " + row.Length + ".", "row");
		}
		byte[] array;
		if (_rows.TryGetValue(key, out byte[] value))
		{
			if (row.SequenceEqual(value))
			{
				return;
			}
			if (value.Length == row.Length)
			{
				row.CopyTo(value);
				array = value;
			}
			else
			{
				array = row.ToArray();
			}
		}
		else
		{
			array = row.ToArray();
		}
		_rows[key] = array;
		_dirty.Add(key);
		Raise(key, array);
	}

	public bool Refresh(TKey key, ReadOnlySpan<byte> row)
	{
		RequireHost();
		if (_rowBytes >= 0 && row.Length != _rowBytes)
		{
			throw new ArgumentException("A row of " + _channel.ModId + "'s table " + _route.Name + " is " + _rowBytes + " bytes, not " + row.Length + ".", "row");
		}
		if (!_rows.TryGetValue(key, out byte[] value))
		{
			return false;
		}
		if (value.Length == row.Length)
		{
			row.CopyTo(value);
		}
		else
		{
			_rows[key] = row.ToArray();
		}
		return true;
	}

	public bool Remove(TKey key)
	{
		RequireHost();
		if (!_rows.Remove(key))
		{
			return false;
		}
		_dirty.Add(key);
		Raise(key, null);
		return true;
	}

	public void Clear()
	{
		RequireHost();
		foreach (TKey item in new List<TKey>(_rows.Keys))
		{
			Remove(item);
		}
	}

	private void RequireHost()
	{
		if (!_channel.IsHost)
		{
			throw new InvalidOperationException("Only the host writes " + _channel.ModId + "'s table " + _route.Name + ".");
		}
	}

	private void Raise(TKey key, byte[]? row)
	{
		try
		{
			this.Changed?.Invoke(key, row);
		}
		catch (Exception ex)
		{
			_channel.Logger.ErrorOnce("core-message-handler-failed", "A " + _channel.ModId + " table handler failed: " + ex);
		}
	}

	private byte[] Encode(byte kind, ICollection<TKey> source)
	{
		List<TKey> sending = _sending;
		sending.AddRange(source);
		int count = sending.Count;
		bool flag = kind == 0;
		int num = 9 + count * ((flag ? 1 : 0) + KeyBytes + ((_rowBytes < 0) ? 4 : 0));
		for (int i = 0; i < count; i++)
		{
			if (_rows.TryGetValue(sending[i], out byte[] value))
			{
				num += value.Length;
			}
		}
		byte[] array = new byte[num];
		array[0] = kind;
		BitConverter.TryWriteBytes(array.AsSpan(1), _revision);
		BitConverter.TryWriteBytes(array.AsSpan(5), count);
		int num2 = 9;
		for (int j = 0; j < count; j++)
		{
			TKey value2 = sending[j];
			if (flag)
			{
				array[num2++] = (_rows.ContainsKey(value2) ? ((byte)1) : ((byte)0));
			}
			MemoryMarshal.Write(array.AsSpan(num2), ref value2);
			num2 += KeyBytes;
			if (_rows.TryGetValue(value2, out byte[] value3))
			{
				if (_rowBytes < 0)
				{
					BitConverter.TryWriteBytes(array.AsSpan(num2), value3.Length);
					num2 += 4;
				}
				value3.CopyTo(array.AsSpan(num2));
				num2 += value3.Length;
			}
		}
		sending.Clear();
		return array;
	}

	private bool Read(ref ReadOnlySpan<byte> body, bool delta, out TKey key, out byte[]? row)
	{
		key = default(TKey);
		row = null;
		bool flag = true;
		if (delta)
		{
			if (body.Length < 1)
			{
				return false;
			}
			flag = body[0] == 1;
			body = body.Slice(1);
		}
		if (body.Length < KeyBytes)
		{
			return false;
		}
		key = MemoryMarshal.Read<TKey>(body);
		body = body.Slice(KeyBytes);
		if (!flag)
		{
			return true;
		}
		int num = _rowBytes;
		if (num < 0)
		{
			if (body.Length < 4)
			{
				return false;
			}
			num = BitConverter.ToInt32(body);
			body = body.Slice(4);
		}
		if (num < 0 || body.Length < num)
		{
			return false;
		}
		row = body.Slice(0, num).ToArray();
		body = body.Slice(num);
		return true;
	}

	private void Receive(ulong sender, byte[] data, int at)
	{
		ReadOnlySpan<byte> body = data.AsSpan(at);
		if (body.Length == 1 && body[0] == 2)
		{
			if (_channel.IsHost)
			{
				_owed.Add(sender);
			}
			return;
		}
		if (!_channel.FromHost(sender))
		{
			if (Net.FirstDrop(_channel.ModId, "net-not-host"))
			{
				Net.NoteDrop(_channel.ModId, "net-not-host", "table '" + _route.Name + "' rows from player " + sender + ", who is not the host");
			}
			return;
		}
		if (body.Length < 9 || body[0] > 1)
		{
			_channel.Malformed(_route, sender, data.Length);
			return;
		}
		uint num = BitConverter.ToUInt32(body.Slice(1));
		int num2 = BitConverter.ToInt32(body.Slice(5));
		body = body.Slice(9);
		if (num2 < 0)
		{
			_channel.Malformed(_route, sender, data.Length);
			return;
		}
		if (data[at] == 1)
		{
			Dictionary<TKey, byte[]> dictionary = new Dictionary<TKey, byte[]>();
			for (int i = 0; i < num2; i++)
			{
				if (!Read(ref body, delta: false, out TKey key, out byte[] row))
				{
					_channel.Malformed(_route, sender, data.Length);
					return;
				}
				dictionary[key] = row;
			}
			if (body.Length != 0)
			{
				_channel.Malformed(_route, sender, data.Length);
				return;
			}
			foreach (TKey key3 in _rows.Keys)
			{
				if (!dictionary.ContainsKey(key3))
				{
					_keys.Add(key3);
				}
			}
			foreach (TKey key4 in _keys)
			{
				_rows.Remove(key4);
				Raise(key4, null);
			}
			_keys.Clear();
			_have = true;
			_revision = num;
			{
				foreach (KeyValuePair<TKey, byte[]> item in dictionary)
				{
					if (!_rows.TryGetValue(item.Key, out byte[] value) || !item.Value.AsSpan().SequenceEqual(value))
					{
						_rows[item.Key] = item.Value;
						Raise(item.Key, item.Value);
					}
				}
				return;
			}
		}
		if (!_have || num != _revision + 1)
		{
			if (Net.FirstDrop(_channel.ModId, "net-table-gap"))
			{
				Net.NoteDrop(_channel.ModId, "net-table-gap", "table '" + _route.Name + "' change " + num + " does not follow the " + _revision + " this player holds; the whole table is asked for again");
			}
			_have = false;
			_askedAt = double.NegativeInfinity;
			return;
		}
		_revision = num;
		for (int j = 0; j < num2; j++)
		{
			if (!Read(ref body, delta: true, out TKey key2, out byte[] row2))
			{
				_channel.Malformed(_route, sender, data.Length);
				_have = false;
				_askedAt = double.NegativeInfinity;
				break;
			}
			if (row2 == null)
			{
				if (_rows.Remove(key2))
				{
					Raise(key2, null);
				}
			}
			else
			{
				_rows[key2] = row2;
				Raise(key2, row2);
			}
		}
	}

	private void Empty()
	{
		_dirty.Clear();
		_revision = 0u;
		if (_rows.Count == 0)
		{
			return;
		}
		_keys.AddRange(_rows.Keys);
		_rows.Clear();
		foreach (TKey key in _keys)
		{
			Raise(key, null);
		}
		_keys.Clear();
	}

	void NetChannel.IPart.EndSession()
	{
		_owed.Clear();
		_have = false;
		Empty();
	}

	void NetChannel.IPart.Forget(ulong player)
	{
		_owed.Remove(player);
	}

	void NetChannel.IPart.OnWorld(NetWorld old, NetWorld next)
	{
		if (next.Number != old.Number && next.Reason != NetWorldReason.Host)
		{
			Empty();
		}
		NetNode node = _channel.Node;
		_have = false;
		_askedAt = node.Now;
		_owed.Clear();
		if (node.IsHost)
		{
			for (int i = 0; i < node.MemberCount; i++)
			{
				_owed.Add(node.Member(i));
			}
		}
	}

	void NetChannel.IPart.Sync(ulong player)
	{
		if (_channel.IsHost)
		{
			_owed.Add(player);
		}
	}

	void NetChannel.IPart.Tick()
	{
		NetNode node = _channel.Node;
		if (!node.IsHost)
		{
			if (!_have && node.World.Number != 0 && !(node.Now - _askedAt < 2.0) && _channel.HostPeer != 0L)
			{
				_askedAt = node.Now;
				NetChannel channel = _channel;
				NetChannel.Route route = _route;
				Span<byte> span = stackalloc byte[1] { 2 };
				channel.Send(route, span, node.Host, 0uL);
			}
			return;
		}
		if (_dirty.Count != 0)
		{
			_revision++;
			byte[] body = Encode(0, _dirty);
			_dirty.Clear();
			if (_owed.Count == 0)
			{
				_channel.SendOwned(_route, body, 0uL);
			}
			else
			{
				for (int i = 0; i < node.MemberCount; i++)
				{
					if (!_owed.Contains(node.Member(i)))
					{
						_channel.SendOwned(_route, body, node.Member(i));
					}
				}
			}
		}
		if (_owed.Count == 0)
		{
			return;
		}
		byte[] body2 = Encode(1, _rows.Keys);
		foreach (ulong item in _owed)
		{
			_channel.SendOwned(_route, body2, item);
		}
		_owed.Clear();
	}
}
