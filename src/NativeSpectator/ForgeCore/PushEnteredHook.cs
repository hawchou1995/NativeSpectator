using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(MWS_Push), "Enter")]
internal static class PushEnteredHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(MWS_Push __instance)
	{
		GameHooks.PushEntered.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(MWS_Push __instance, bool __runOriginal)
	{
		GameHooks.PushEntered.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, MWS_Push __instance)
	{
		if (__exception != null)
		{
			GameHooks.PushEntered.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
