using System;

namespace ForgeCore;

internal interface INetTransport
{
	ulong Local { get; }

	ulong Host { get; }

	void Register(string name, Action<ulong, byte[]> receive);

	void Send(string name, byte[] data, ulong to, NetDelivery delivery);

	int Others(ulong[] into);

	bool IsHuman(ulong lookup);
}
