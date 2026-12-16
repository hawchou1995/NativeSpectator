using System;
using CellMenu;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(CM_ExpeditionWindow), "SetVisible")]
internal static class ExpeditionWindowVisibleHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(CM_ExpeditionWindow __instance, bool visible, bool inMenuBar)
	{
		GameHooks.ExpeditionWindowVisible.RunBefore((__instance, visible, inMenuBar));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(CM_ExpeditionWindow __instance, bool visible, bool inMenuBar, bool __runOriginal)
	{
		GameHooks.ExpeditionWindowVisible.RunAfter((__instance, visible, inMenuBar), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, CM_ExpeditionWindow __instance, bool visible, bool inMenuBar)
	{
		if (__exception != null)
		{
			GameHooks.ExpeditionWindowVisible.RunFaulted((__instance, visible, inMenuBar), __exception);
		}
		return __exception;
	}
}
