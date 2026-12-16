using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "Hitreact")]
internal static class PlayerFlinchHook
{
	[HarmonyPrefix]
	private static bool Before()
	{
		return !PlayerStats.Calm();
	}
}
