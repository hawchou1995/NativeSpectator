using System;

namespace ForgeCore;

public sealed class NetBytes
{
	private readonly NetChannel _channel;

	private readonly NetChannel.Route _route;

	internal NetBytes(NetChannel channel, NetChannel.Route route)
	{
		_channel = channel;
		_route = route;
	}

	public bool ToHost(byte[] body)
	{
		ulong hostPeer = _channel.HostPeer;
		if (hostPeer != 0L)
		{
			_channel.Send(_route, body, hostPeer, 0uL);
		}
		return hostPeer != 0;
	}

	public void To(ulong player, byte[] body)
	{
		NetChannel channel = _channel;
		NetChannel.Route route = _route;
		ReadOnlySpan<byte> body2 = body;
		if (player == 0L)
		{
			throw new ArgumentException("Name the player.", "player");
		}
		channel.Send(route, body2, player, 0uL);
	}

	public void Broadcast(byte[] body)
	{
		_channel.Send(_route, body, 0uL, 0uL);
	}
}
