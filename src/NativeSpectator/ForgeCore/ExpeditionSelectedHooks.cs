using Globals;
using HarmonyLib;

namespace ForgeCore;

internal static class ExpeditionSelectedHooks
{
	[HarmonyPatch(typeof(RundownManager), "MasterSelectActiveExpedition")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void Selected(eRundownKey __0, eRundownTier __1, int __2, uint __4)
	{
		GameEvents.NoteExpeditionSelected((__0 == eRundownKey.Local) ? new uint?(__4) : null, (int)__1, __2);
	}

	[HarmonyPatch(typeof(RundownManager), "SetActiveExpedition")]
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void Stored(pActiveExpedition __0)
	{
		if (!Session.IsHost)
		{
			GameEvents.NoteExpeditionSelected((__0.rundownType == eRundownKey.Local) ? new uint?(Global.RundownIdToLoad) : null, (int)__0.tier, __0.expeditionIndex);
		}
	}
}
