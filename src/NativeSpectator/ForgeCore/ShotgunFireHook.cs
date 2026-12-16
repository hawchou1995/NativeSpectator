using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(Shotgun), "Fire")]
internal static class ShotgunFireHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Shotgun __instance)
	{
		GameHooks.Fire.Shotgun.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(Shotgun __instance, bool __runOriginal)
	{
		GameHooks.Fire.Shotgun.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, Shotgun __instance)
	{
		if (__exception != null)
		{
			GameHooks.Fire.Shotgun.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
