using System;

namespace ForgeCore;

public sealed class PlayerNoiseLease : IDisposable
{
	internal int Player { get; }

	internal int Id { get; }

	public float Multiplier { get; }

	public string Owner { get; }

	public bool Active => PlayerNoise.Held(this);

	internal PlayerNoiseLease(int player, int id, float multiplier, string owner)
	{
		Player = player;
		Id = id;
		Multiplier = multiplier;
		Owner = owner;
	}

	public void Dispose()
	{
		PlayerNoise.End(this);
	}
}
