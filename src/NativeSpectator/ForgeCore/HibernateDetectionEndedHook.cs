using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ES_Hibernate), "DoEndDetection")]
internal static class HibernateDetectionEndedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ES_Hibernate __instance)
	{
		GameHooks.HibernateDetectionEnded.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ES_Hibernate __instance, bool __runOriginal)
	{
		GameHooks.HibernateDetectionEnded.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ES_Hibernate __instance)
	{
		if (__exception != null)
		{
			GameHooks.HibernateDetectionEnded.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
