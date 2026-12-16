using System;
using GameData;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(WorldEventManager), "ExecuteEvent_Internal")]
internal static class WorldEventExecutedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(WardenObjectiveEventData __0, float __1, out WorldEventCall __state)
	{
		__state = new WorldEventCall(__0, __1);
		GameHooks.WorldEventExecuted.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(WorldEventCall __state, bool __result, bool __runOriginal)
	{
		__state.Result = __result;
		GameHooks.WorldEventExecuted.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, WorldEventCall __state)
	{
		if (__exception != null)
		{
			GameHooks.WorldEventExecuted.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
