using GameData;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(PLOC_Jump), "Enter")]
internal static class PlayerJumpHook
{
	[HarmonyPrefix]
	private static void Before(PLOC_Jump __instance, out float __state)
	{
		__state = 0f;
		if (!PlayerStats.Jumping)
		{
			return;
		}
		PlayerAgent owner = __instance.m_owner;
		float num = PlayerStats.JumpSpeed(owner);
		if (num != 1f)
		{
			PlayerDataBlock playerData = owner.PlayerData;
			if (playerData != null)
			{
				__state = playerData.jumpVelInitial;
				playerData.jumpVelInitial = __state * num;
			}
		}
	}

	[HarmonyPostfix]
	private static void After(PLOC_Jump __instance, float __state)
	{
		if (!(__state <= 0f))
		{
			PlayerDataBlock playerDataBlock = __instance.m_owner?.PlayerData;
			if (playerDataBlock != null)
			{
				playerDataBlock.jumpVelInitial = __state;
			}
		}
	}
}
