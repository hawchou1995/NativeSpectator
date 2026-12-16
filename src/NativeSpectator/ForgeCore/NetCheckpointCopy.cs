using System;

namespace ForgeCore;

public sealed class NetCheckpointCopy : NetChannel.IPart
{
	private readonly NetChannel _channel;

	private readonly NetChannel.Route _route;

	public byte[]? Value { get; private set; }

	public event Action? Changed;

	internal NetCheckpointCopy(NetChannel channel, string name, int version, int maxBytes)
	{
		_channel = channel;
		_route = channel.Claim(name, NetDelivery.Reliable, NetScope.World, chunked: true, maxBytes, "copy:" + NetFormat.Bytes(version), Receive, this);
		channel.Add(this);
	}

	public void Publish(byte[] data)
	{
		if (!_channel.IsHost)
		{
			throw new InvalidOperationException("Only the host publishes " + _channel.ModId + "'s checkpoint copy.");
		}
		Value = (byte[])data.Clone();
		_channel.Send(_route, Value, 0uL, 0uL);
	}

	private void Receive(ulong sender, byte[] data, int at)
	{
		if (!_channel.FromHost(sender))
		{
			if (Net.FirstDrop(_channel.ModId, "net-not-host"))
			{
				Net.NoteDrop(_channel.ModId, "net-not-host", "a checkpoint copy from player " + sender + ", who is not the host");
			}
		}
		else
		{
			Value = ((at == 0) ? data : data.AsSpan(at).ToArray());
			this.Changed?.Invoke();
		}
	}

	void NetChannel.IPart.EndSession()
	{
		Value = null;
	}

	void NetChannel.IPart.Forget(ulong player)
	{
	}

	void NetChannel.IPart.OnWorld(NetWorld old, NetWorld next)
	{
		if (next.Number != old.Number)
		{
			if (next.Reason != NetWorldReason.Host)
			{
				Value = null;
			}
			else if (_channel.IsHost && Value != null)
			{
				_channel.Send(_route, Value, 0uL, 0uL);
			}
		}
	}

	void NetChannel.IPart.Sync(ulong player)
	{
		if (_channel.IsHost && Value != null)
		{
			_channel.Send(_route, Value, player, 0uL);
		}
	}

	void NetChannel.IPart.Tick()
	{
	}
}
