using Player;

namespace ForgeCore;

public readonly struct PlayerInfo
{
	public PlayerAgent Agent { get; }

	public ulong Lookup { get; }

	public int Slot { get; }

	public bool IsLocal { get; }

	public bool IsBot { get; }

	public string Name => Agent.Owner?.NickName ?? "";

	public PlayerInfo(PlayerAgent agent, ulong lookup, int slot, bool isLocal, bool isBot)
	{
		Agent = agent;
		Lookup = lookup;
		Slot = slot;
		IsLocal = isLocal;
		IsBot = isBot;
	}
}
