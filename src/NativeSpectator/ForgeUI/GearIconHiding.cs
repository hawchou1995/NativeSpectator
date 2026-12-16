using System;
using HarmonyLib;

namespace ForgeUI;

[PatchGroup(PatchGroup.GearIcons)]
[HarmonyPatch(typeof(GearIconRendering), "RenderIconJob")]
internal static class GearIconHiding
{
	[HarmonyPrefix]
	private static void Prefix(GearIconRendering.IconRenderJob __0)
	{
		try
		{
			GearIcons.Hide(__0?.loadedGearGO);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-gear-icon-hide", "Gear icon gear could not be hidden; it stays visible at the world origin while it is drawn: " + ex);
		}
	}
}
