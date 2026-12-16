using System;
using HarmonyLib;
using LevelGeneration;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_WardenObjective_Reactor), "SetGUIMessage")]
internal static class ReactorMessageHook
{
	private static readonly ReactorMessageCall Call = new ReactorMessageCall();

	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_WardenObjective_Reactor __instance, bool visible, ref string msg, string timerPrefix, string timerSuffix)
	{
		GameHooks.ReactorMessage.RunBefore(Call.Fill(__instance, visible, msg, timerPrefix, timerSuffix));
		msg = Call.Message;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(LG_WardenObjective_Reactor __instance, bool visible, string msg, string timerPrefix, string timerSuffix, bool __runOriginal)
	{
		GameHooks.ReactorMessage.RunAfter(Call.Fill(__instance, visible, msg, timerPrefix, timerSuffix), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, LG_WardenObjective_Reactor __instance, bool visible, string msg, string timerPrefix, string timerSuffix)
	{
		if (__exception != null)
		{
			GameHooks.ReactorMessage.RunFaulted(Call.Fill(__instance, visible, msg, timerPrefix, timerSuffix), __exception);
		}
		return __exception;
	}
}
