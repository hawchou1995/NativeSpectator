using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ES_HibernateWakeUp), "DoWakeup")]
internal static class HibernateWakeupStartedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ES_HibernateWakeUp __instance, bool turn, int index, float delay, bool isPropagatedWakeup)
	{
		GameHooks.HibernateWakeupStarted.RunBefore((__instance, turn, index, delay, isPropagatedWakeup));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ES_HibernateWakeUp __instance, bool turn, int index, float delay, bool isPropagatedWakeup, bool __runOriginal)
	{
		GameHooks.HibernateWakeupStarted.RunAfter((__instance, turn, index, delay, isPropagatedWakeup), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ES_HibernateWakeUp __instance, bool turn, int index, float delay, bool isPropagatedWakeup)
	{
		if (__exception != null)
		{
			GameHooks.HibernateWakeupStarted.RunFaulted((__instance, turn, index, delay, isPropagatedWakeup), __exception);
		}
		return __exception;
	}
}
