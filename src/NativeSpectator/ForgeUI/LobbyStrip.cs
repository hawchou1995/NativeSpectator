using System;
using System.Collections.Generic;
using SNetwork;

namespace ForgeUI;

public sealed class LobbyStrip
{
	public string Id { get; }

	internal UIKitMod Mod { get; }

	internal Func<SNet_Player, IReadOnlyList<LobbyStripItem>?> Items { get; }

	internal int Max { get; }

	internal LobbyStrip(string id, UIKitMod mod, Func<SNet_Player, IReadOnlyList<LobbyStripItem>?> items, int max)
	{
		Id = id;
		Mod = mod;
		Items = items;
		Max = max;
	}

	public void Remove()
	{
		LobbyStrips.Remove(this);
	}
}
