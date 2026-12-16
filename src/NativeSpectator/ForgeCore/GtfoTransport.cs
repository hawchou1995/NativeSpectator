using System;
using GTFO.API;
using Il2CppSystem.Collections.Generic;
using SNetwork;

namespace ForgeCore;

internal sealed class GtfoTransport : INetTransport
{
	public ulong Local => SNet.LocalPlayer?.Lookup ?? 0;

	public ulong Host => SNet.Master?.Lookup ?? 0;

	public void Register(string name, Action<ulong, byte[]> receive)
	{
		NetworkAPI.RegisterFreeSizedEvent(name, receive);
	}

	public void Send(string name, byte[] data, ulong to, NetDelivery delivery)
	{
		if (SNet.TryGetPlayer(to, out var player) && player != null)
		{
			NetworkAPI.InvokeFreeSizedEvent(name, data, player, (delivery == NetDelivery.Lossy) ? SNet_ChannelType.GameNonCritical : SNet_ChannelType.GameOrderCritical);
		}
	}

	public int Others(ulong[] into)
	{
		List<SNet_Player> list = SNet.SessionHub?.PlayersInSession;
		if (list == null)
		{
			return 0;
		}
		ulong local = Local;
		int num = 0;
		for (int i = 0; i < list.Count; i++)
		{
			if (num >= into.Length)
			{
				break;
			}
			SNet_Player sNet_Player = list[i];
			if (!(sNet_Player == null) && !sNet_Player.IsBot && sNet_Player.Lookup != local)
			{
				into[num++] = sNet_Player.Lookup;
			}
		}
		return num;
	}

	public bool IsHuman(ulong lookup)
	{
		if (SNet.TryGetPlayer(lookup, out var player) && player != null)
		{
			return !player.IsBot;
		}
		return false;
	}
}
