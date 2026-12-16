using System;
using HarmonyLib;

namespace ForgeUI;

[PatchGroup(PatchGroup.GearIcons)]
[HarmonyPatch(typeof(GearIconRendering), "LoadGearForIconJob")]
internal static class GearIconJob
{
	[HarmonyPrefix]
	private static bool Prefix(GearIconRendering.IconRenderJob __0)
	{
		bool flag;
		try
		{
			flag = GearIcons.Load(__0);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-gear-icon-job", "Gear icon job could not be loaded; the game loads it: " + ex);
			flag = false;
		}
		GearIcons.Building = !flag;
		return !flag;
	}

	[HarmonyFinalizer]
	private static Exception? Finalizer(Exception? __exception)
	{
		GearIcons.Building = false;
		return __exception;
	}
}
