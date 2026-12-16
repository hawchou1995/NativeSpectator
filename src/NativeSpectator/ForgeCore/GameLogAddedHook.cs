using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(PUI_GameEventLog), "AddLogItem")]
internal static class GameLogAddedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(string log, eGameEventChatLogType type)
	{
		GameHooks.GameLogAdded.RunBefore((log, type));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(string log, eGameEventChatLogType type, bool __runOriginal)
	{
		GameHooks.GameLogAdded.RunAfter((log, type), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, string log, eGameEventChatLogType type)
	{
		if (__exception != null)
		{
			GameHooks.GameLogAdded.RunFaulted((log, type), __exception);
		}
		return __exception;
	}
}
