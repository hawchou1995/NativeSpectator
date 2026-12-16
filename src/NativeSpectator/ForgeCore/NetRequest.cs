using System;
using System.Collections.Generic;
using System.IO;

namespace ForgeCore;

public sealed class NetRequest : NetChannel.IPart
{
	private sealed class Pending
	{
		internal ulong To;

		internal byte[] Body;

		internal Action<NetAnswer> Done;

		internal double Deadline;

		internal bool ToHost;

		internal bool Waiting;
	}

	private sealed class Window
	{
		internal uint Floor;

		internal readonly Dictionary<uint, bool> Seen = new Dictionary<uint, bool>();
	}

	private const int MaxSeen = 4096;

	private readonly NetChannel _channel;

	private readonly NetChannel.Route _ask;

	private readonly NetChannel.Route _answer;

	private readonly Action<NetAsk> _serve;

	private readonly Dictionary<uint, Pending> _pending = new Dictionary<uint, Pending>();

	private readonly Dictionary<ulong, Window> _ledger = new Dictionary<ulong, Window>();

	private readonly List<uint> _ids = new List<uint>(4);

	private uint _nextId;

	internal NetRequest(NetChannel channel, string name, int version, Action<NetAsk> serve, int maxBytes)
	{
		_channel = channel;
		_serve = serve ?? throw new ArgumentNullException("serve");
		_ask = channel.Claim(name, NetDelivery.Reliable, NetScope.Checkpoint, chunked: true, maxBytes + 8, "request:" + NetFormat.Bytes(version), ReceiveAsk);
		_answer = channel.Claim(name + "/answer", NetDelivery.Reliable, NetScope.Checkpoint, chunked: true, maxBytes + 5, "answer:" + NetFormat.Bytes(version), ReceiveAnswer);
		channel.Add(this);
	}

	public uint Ask(ulong to, byte[] body, Action<NetAnswer> done, double seconds = 10.0)
	{
		if (done == null)
		{
			throw new ArgumentNullException("done");
		}
		uint num = ++_nextId;
		NetNode node = _channel.Node;
		Pending pending = new Pending
		{
			To = to,
			Body = body,
			Done = done,
			Deadline = node.Now + seconds,
			ToHost = (to != 0L && to == node.Host)
		};
		_pending[num] = pending;
		if (_channel.Compatible(to))
		{
			SendAsk(num, pending);
		}
		else
		{
			Complete(num, NetAnswerStatus.Left);
		}
		return num;
	}

	public uint AskHost(byte[] body, Action<NetAnswer> done, double seconds = 10.0)
	{
		return Ask(_channel.HostPeer, body, done, seconds);
	}

	private void SendAsk(uint id, Pending pending)
	{
		uint num = id;
		foreach (uint key in _pending.Keys)
		{
			if (key < num)
			{
				num = key;
			}
		}
		byte[] array = new byte[8 + pending.Body.Length];
		BitConverter.TryWriteBytes(array.AsSpan(0), id);
		BitConverter.TryWriteBytes(array.AsSpan(4), num);
		pending.Body.CopyTo(array, 8);
		pending.Waiting = false;
		_channel.Send(_ask, array, pending.To, 0uL);
	}

	private void ReceiveAsk(ulong sender, byte[] data, int at)
	{
		if (data.Length - at < 8)
		{
			_channel.Malformed(_ask, sender, data.Length);
			return;
		}
		uint num = BitConverter.ToUInt32(data, at);
		uint num2 = BitConverter.ToUInt32(data, at + 4);
		if (!_ledger.TryGetValue(sender, out Window value))
		{
			value = (_ledger[sender] = new Window());
		}
		if (num2 > value.Floor)
		{
			value.Floor = num2;
			foreach (uint key in value.Seen.Keys)
			{
				if (key < num2)
				{
					_ids.Add(key);
				}
			}
			foreach (uint id in _ids)
			{
				value.Seen.Remove(id);
			}
			_ids.Clear();
		}
		if (num < value.Floor || value.Seen.Count >= 4096)
		{
			if (Net.FirstDrop(_channel.ModId, "net-request-stale"))
			{
				Net.NoteDrop(_channel.ModId, "net-request-stale", "request '" + _ask.Name + "' number " + num + " from player " + sender + " is below the " + value.Floor + " that player had settled, or that player has " + 4096 + " unsettled");
			}
			return;
		}
		if (value.Seen.TryGetValue(num, out var value2))
		{
			if (value2)
			{
				Send(sender, num, NetAnswerStatus.AlreadyRan, Array.Empty<byte>());
			}
			else if (Net.FirstDrop(_channel.ModId, "net-request-duplicate"))
			{
				Net.NoteDrop(_channel.ModId, "net-request-duplicate", "request '" + _ask.Name + "' number " + num + " from player " + sender + " arrived again while it runs");
			}
			return;
		}
		value.Seen[num] = false;
		try
		{
			_serve(new NetAsk(this, sender, num, data.AsSpan(at + 8).ToArray()));
		}
		catch
		{
			value.Seen[num] = true;
			throw;
		}
	}

	internal void Reply(ulong to, uint id, byte[] body)
	{
		if (_ledger.TryGetValue(to, out Window value) && value.Seen.ContainsKey(id))
		{
			value.Seen[id] = true;
		}
		Send(to, id, NetAnswerStatus.Answered, body);
	}

	private void Send(ulong to, uint id, NetAnswerStatus status, byte[] body)
	{
		byte[] array = new byte[5 + body.Length];
		BitConverter.TryWriteBytes(array.AsSpan(0), id);
		array[4] = (byte)status;
		body.CopyTo(array, 5);
		_channel.Send(_answer, array, to, 0uL);
	}

	private void ReceiveAnswer(ulong sender, byte[] data, int at)
	{
		if (data.Length - at < 5 || data[at + 4] > 1)
		{
			_channel.Malformed(_answer, sender, data.Length);
			return;
		}
		uint num = BitConverter.ToUInt32(data, at);
		if (!_pending.TryGetValue(num, out Pending value) || value.To != sender)
		{
			if (Net.FirstDrop(_channel.ModId, "net-answer-unknown"))
			{
				Net.NoteDrop(_channel.ModId, "net-answer-unknown", "an answer to request '" + _ask.Name + "' number " + num + " from player " + sender + " matches nothing this player waits on");
			}
		}
		else
		{
			_pending.Remove(num);
			value.Done(new NetAnswer(num, sender, (NetAnswerStatus)data[at + 4], data.AsSpan(at + 5).ToArray()));
		}
	}

	private void Complete(uint id, NetAnswerStatus status)
	{
		if (!_pending.Remove(id, out Pending value))
		{
			return;
		}
		try
		{
			value.Done(new NetAnswer(id, value.To, status, Array.Empty<byte>()));
		}
		catch (Exception ex)
		{
			_channel.Logger.ErrorOnce("core-message-handler-failed", "A " + _channel.ModId + " request handler failed: " + ex);
		}
	}

	private void CompleteAll<TState>(TState state, Func<TState, Pending, bool> which, NetAnswerStatus status)
	{
		if (_pending.Count == 0)
		{
			return;
		}
		foreach (KeyValuePair<uint, Pending> item in _pending)
		{
			if (which(state, item.Value))
			{
				_ids.Add(item.Key);
			}
		}
		uint[] array = _ids.ToArray();
		_ids.Clear();
		uint[] array2 = array;
		foreach (uint id in array2)
		{
			Complete(id, status);
		}
	}

	public byte[] CaptureLedger()
	{
		using MemoryStream memoryStream = new MemoryStream();
		using (BinaryWriter binaryWriter = new BinaryWriter(memoryStream))
		{
			binaryWriter.Write(_ledger.Count);
			foreach (KeyValuePair<ulong, Window> item in _ledger)
			{
				binaryWriter.Write(item.Key);
				binaryWriter.Write(item.Value.Floor);
				binaryWriter.Write(item.Value.Seen.Count);
				foreach (KeyValuePair<uint, bool> item2 in item.Value.Seen)
				{
					binaryWriter.Write(item2.Key);
					binaryWriter.Write(item2.Value);
				}
			}
		}
		return memoryStream.ToArray();
	}

	public void RestoreLedger(byte[] data)
	{
		using BinaryReader binaryReader = new BinaryReader(new MemoryStream(data));
		Dictionary<ulong, Window> dictionary = new Dictionary<ulong, Window>();
		int num = binaryReader.ReadInt32();
		for (int i = 0; i < num; i++)
		{
			Window window = new Window();
			dictionary[binaryReader.ReadUInt64()] = window;
			window.Floor = binaryReader.ReadUInt32();
			int num2 = binaryReader.ReadInt32();
			for (int j = 0; j < num2; j++)
			{
				window.Seen[binaryReader.ReadUInt32()] = true;
				binaryReader.ReadBoolean();
			}
		}
		_ledger.Clear();
		foreach (KeyValuePair<ulong, Window> item in dictionary)
		{
			_ledger[item.Key] = item.Value;
		}
	}

	void NetChannel.IPart.EndSession()
	{
		_ledger.Clear();
		CompleteAll(0, (int _, Pending _) => true, NetAnswerStatus.Left);
	}

	void NetChannel.IPart.Forget(ulong player)
	{
		_ledger.Remove(player);
		CompleteAll(player, (ulong who, Pending pending) => pending.To == who, NetAnswerStatus.Left);
	}

	void NetChannel.IPart.OnWorld(NetWorld old, NetWorld next)
	{
		if (_pending.Count == 0)
		{
			return;
		}
		NetNode node = _channel.Node;
		bool flag = next.Reason == NetWorldReason.Host && !node.IsHost;
		if (flag)
		{
			foreach (KeyValuePair<uint, Pending> item in _pending)
			{
				if (item.Value.ToHost)
				{
					_ids.Add(item.Key);
				}
			}
		}
		uint[] array = _ids.ToArray();
		_ids.Clear();
		CompleteAll(flag, (bool moving, Pending pending) => !moving || !pending.ToHost, NetAnswerStatus.WorldChanged);
		uint[] array2 = array;
		foreach (uint key in array2)
		{
			if (_pending.TryGetValue(key, out Pending value))
			{
				value.To = node.Host;
				value.Waiting = true;
			}
		}
		Resend(node.Host);
	}

	void NetChannel.IPart.Sync(ulong player)
	{
		Resend(player);
	}

	private void Resend(ulong player)
	{
		if (_pending.Count == 0 || !_channel.Compatible(player))
		{
			return;
		}
		foreach (KeyValuePair<uint, Pending> item in _pending)
		{
			if (item.Value.Waiting && item.Value.To == player)
			{
				SendAsk(item.Key, item.Value);
			}
		}
	}

	void NetChannel.IPart.Tick()
	{
		CompleteAll(_channel.Node.Now, (double now, Pending pending) => now >= pending.Deadline, NetAnswerStatus.TimedOut);
	}
}
