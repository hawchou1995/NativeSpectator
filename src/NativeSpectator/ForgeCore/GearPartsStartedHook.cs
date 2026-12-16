using System;
using ForgeUI;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(GearPartSpawner._SpawnAllParts_d__15), "MoveNext")]
internal static class GearPartsStartedHook
{
	[HarmonyPostfix]
	private static void Postfix(GearPartSpawner._SpawnAllParts_d__15 __instance, bool __result)
	{
		try
		{
			GearPartSpawner _4__this = __instance.__4__this;
			if (_4__this != null)
			{
				LoanedGun.PartsStepped(_4__this, __instance, __result);
				GearIcons.PartsStepped(_4__this);
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-reading-games-part-spawner-failed", "Reading the game's part spawner failed: " + ex);
		}
	}
}
