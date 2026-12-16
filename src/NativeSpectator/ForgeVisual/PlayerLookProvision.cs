using System;
using SNetwork;

namespace ForgeVisual;

public sealed class PlayerLookProvision : IDisposable
{
	internal IPlayerLookProvider Provider { get; }

	internal string Id { get; }

	internal PlayerLookProvision(string id, IPlayerLookProvider provider)
	{
		Id = id;
		Provider = provider;
	}

	public void Changed(SNet_Player player)
	{
		if (PlayerLooks.Current == this)
		{
			PlayerLooks.Raise(player);
		}
	}

	public void Dispose()
	{
		PlayerLooks.Withdraw(this);
	}
}
