using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch]
internal static class InteractionSwitchHook
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.PropertySetter(typeof(PlayerInteraction), "CameraRayInteractionEnabled");
		yield return AccessTools.PropertySetter(typeof(PlayerInteraction), "SphereCheckInteractionEnabled");
		yield return AccessTools.PropertySetter(typeof(PlayerInteraction), "LadderInteractionEnabled");
	}

	[HarmonyPrefix]
	private static void Before(MethodBase __originalMethod, ref bool value)
	{
		string name = __originalMethod.Name;
		int num = ((!(name == "set_CameraRayInteractionEnabled")) ? ((name == "set_SphereCheckInteractionEnabled") ? 1 : 2) : 0);
		int index = num;
		value = InputLease.InteractionWritten(index, value);
	}
}
