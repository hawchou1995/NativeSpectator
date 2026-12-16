using System;
using Enemies;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ES_HibernateWakeUp), "ActivateState")]
internal static class HibernateWakeActivatedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Before(ES_HibernateWakeUp __instance, float distance, float delay, bool isPropagatedWakeup)
	{
		(ES_HibernateWakeUp, float, float, bool) call = (__instance, distance, delay, isPropagatedWakeup);
		bool num = GameHooks.HibernateWakeActivated.Skipped(call);
		GameHooks.HibernateWakeActivated.RunBefore(call);
		return !num;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ES_HibernateWakeUp __instance, float distance, float delay, bool isPropagatedWakeup, bool __runOriginal)
	{
		GameHooks.HibernateWakeActivated.RunAfter((__instance, distance, delay, isPropagatedWakeup), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ES_HibernateWakeUp __instance, float distance, float delay, bool isPropagatedWakeup)
	{
		if (__exception != null)
		{
			GameHooks.HibernateWakeActivated.RunFaulted((__instance, distance, delay, isPropagatedWakeup), __exception);
		}
		return __exception;
	}
}
