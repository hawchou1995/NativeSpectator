using GameData;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(PLOC_Base), "UpdateVerticalVelocityInAir")]
internal static class PlayerRiseHook
{
	[HarmonyPrefix]
	private static void Before(PLOC_Base __instance, out float __state)
	{
		__state = 0f;
		if (!PlayerStats.Jumping)
		{
			return;
		}
		PlayerAgent owner = __instance.m_owner;
		float num = PlayerStats.JumpSpeed(owner);
		if (num != 1f && !(owner.Locomotion == null) && !(owner.Locomotion.VerticalVelocity.y <= 0f))
		{
			PlayerDataBlock playerData = owner.PlayerData;
			if (playerData != null)
			{
				__state = playerData.jumpVerticalVelocityMax;
				playerData.jumpVerticalVelocityMax = __state * num;
			}
		}
	}

	[HarmonyPostfix]
	private static void After(PLOC_Base __instance, float __state)
	{
		if (!(__state <= 0f))
		{
			PlayerDataBlock playerDataBlock = __instance.m_owner?.PlayerData;
			if (playerDataBlock != null)
			{
				playerDataBlock.jumpVerticalVelocityMax = __state;
			}
		}
	}
}
