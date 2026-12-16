using System;
using Player;

namespace ForgeCore;

public static class PlayerNoise
{
	private static readonly NoiseScaleBook Book = new NoiseScaleBook();

	internal static bool Active => Book.Count != 0;

	public static PlayerNoiseLease Scale(PlayerAgent player, float multiplier, string owner)
	{
		if (player == null)
		{
			throw new ArgumentNullException("player");
		}
		Patches.Ensure("PlayerNoise", typeof(PlayerNoiseHooks));
		Book.Add(player.GlobalID, multiplier, out var id);
		return new PlayerNoiseLease(player.GlobalID, id, multiplier, owner);
	}

	internal static bool Held(PlayerNoiseLease lease)
	{
		return Book.Has(lease.Player, lease.Id);
	}

	internal static void End(PlayerNoiseLease lease)
	{
		Book.Remove(lease.Player, lease.Id);
	}

	internal static void Clear()
	{
		Book.Clear();
	}

	internal static float Factor(int player, bool movementNoise)
	{
		return Book.Factor(player, movementNoise);
	}
}
