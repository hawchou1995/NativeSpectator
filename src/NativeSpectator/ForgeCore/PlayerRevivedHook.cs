using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(PLOC_Downed), "OnPlayerRevived")]
internal static class PlayerRevivedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(PLOC_Downed __instance)
	{
		GameHooks.PlayerRevived.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(PLOC_Downed __instance, bool __runOriginal)
	{
		GameHooks.PlayerRevived.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, PLOC_Downed __instance)
	{
		if (__exception != null)
		{
			GameHooks.PlayerRevived.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
