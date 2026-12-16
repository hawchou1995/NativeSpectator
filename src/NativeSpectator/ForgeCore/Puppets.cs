using System;
using System.Collections.Generic;
using Enemies;
using Player;
using SNetwork;

namespace ForgeCore;

public static class Puppets
{
	internal static readonly HashSet<IntPtr> HeldPlayers = new HashSet<IntPtr>();

	public static bool Playback { get; set; }

	public static bool IsPuppet(EnemyAgent? enemy)
	{
		if (PuppetAttackHook.Held.Count != 0 && enemy != null)
		{
			return PuppetAttackHook.Held.Contains(enemy.Pointer);
		}
		return false;
	}

	public static bool IsPuppet(PlayerAgent? player)
	{
		if (HeldPlayers.Count != 0 && player != null)
		{
			return HeldPlayers.Contains(player.Pointer);
		}
		return false;
	}

	public static EnemyPuppet? Enemy(EnemyAgent enemy, string owner)
	{
		if (NativeObjects.Gone(enemy) || !enemy.Alive || enemy.AI == null || enemy.Anim == null)
		{
			return null;
		}
		return new EnemyPuppet(enemy, owner);
	}

	public static int OpenBotSlots(int count)
	{
		int num = 0;
		for (int i = 0; i < SNet.Slots.PlayerSlots.Length; i++)
		{
			if (num >= count)
			{
				break;
			}
			if (SNet.Slots.GetPlayerInSlot(i) == null && SNet.Slots.SetSlotPermission(i, SNet_PlayerSlotManager.SlotPermission.Bot))
			{
				num++;
			}
		}
		return num;
	}

	public static PlayerPuppet? Player(PlayerAgent agent, string owner)
	{
		if (NativeObjects.Gone(agent) || agent.Locomotion == null || agent.IsLocallyOwned)
		{
			return null;
		}
		return new PlayerPuppet(agent, owner);
	}
}
