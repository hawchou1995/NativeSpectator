using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(Dam_PlayerDamageLocal), "ReceiveSetDead")]
internal static class LocalPlayerDiedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Dam_PlayerDamageLocal __instance)
	{
		GameHooks.LocalPlayerDied.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(Dam_PlayerDamageLocal __instance, bool __runOriginal)
	{
		GameHooks.LocalPlayerDied.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, Dam_PlayerDamageLocal __instance)
	{
		if (__exception != null)
		{
			GameHooks.LocalPlayerDied.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
