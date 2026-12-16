using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace ForgeCore;

public sealed class NetEvent<T> where T : unmanaged
{
	private readonly NetChannel _channel;

	private readonly NetChannel.Route _route;

	internal NetEvent(NetChannel channel, NetChannel.Route route)
	{
		_channel = channel;
		_route = route;
	}

	public bool ToHost(T message)
	{
		ulong hostPeer = _channel.HostPeer;
		if (hostPeer != 0L)
		{
			To(hostPeer, message);
		}
		return hostPeer != 0;
	}

	public void To(ulong player, T message)
	{
		if (player == 0L)
		{
			throw new ArgumentException("Name the player.", "player");
		}
		Span<byte> span = stackalloc byte[Unsafe.SizeOf<T>()];
		MemoryMarshal.Write(span, ref message);
		_channel.Send(_route, span, player, 0uL);
	}

	public void Broadcast(T message)
	{
		BroadcastExcept(message, 0uL);
	}

	public void BroadcastExcept(T message, ulong except)
	{
		Span<byte> span = stackalloc byte[Unsafe.SizeOf<T>()];
		MemoryMarshal.Write(span, ref message);
		_channel.Send(_route, span, 0uL, except);
	}
}
