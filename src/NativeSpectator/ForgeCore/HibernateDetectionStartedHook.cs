using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ES_Hibernate), "DoStartDetection")]
internal static class HibernateDetectionStartedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ES_Hibernate __instance)
	{
		GameHooks.HibernateDetectionStarted.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ES_Hibernate __instance, bool __runOriginal)
	{
		GameHooks.HibernateDetectionStarted.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ES_Hibernate __instance)
	{
		if (__exception != null)
		{
			GameHooks.HibernateDetectionStarted.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
