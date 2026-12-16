using System;
using HarmonyLib;
using UnityEngine;

namespace ForgeUI;

[PatchGroup(PatchGroup.GearIcons)]
[HarmonyPatch(typeof(GearIconRendering), "RenderIconPrep")]
internal static class GearIconFraming
{
	[HarmonyPostfix]
	private static void Postfix(GearIconRendering.IconRenderJob __0, ref Bounds __result)
	{
		try
		{
			GearIcons.Frame(__0, ref __result);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-gear-icon-framing", "Gear icon framing could not leave additions out; the game's framing stays: " + ex);
		}
	}
}
