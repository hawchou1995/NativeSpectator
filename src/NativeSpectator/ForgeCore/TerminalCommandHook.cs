using System;
using HarmonyLib;
using LevelGeneration;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_ComputerTerminalCommandInterpreter), "ReceiveCommand")]
internal static class TerminalCommandHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_ComputerTerminalCommandInterpreter __instance, TERM_Command cmd, string inputLine)
	{
		GameHooks.TerminalCommand.RunBefore((__instance, cmd, inputLine));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(LG_ComputerTerminalCommandInterpreter __instance, TERM_Command cmd, string inputLine, bool __runOriginal)
	{
		GameHooks.TerminalCommand.RunAfter((__instance, cmd, inputLine), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, LG_ComputerTerminalCommandInterpreter __instance, TERM_Command cmd, string inputLine)
	{
		if (__exception != null)
		{
			GameHooks.TerminalCommand.RunFaulted((__instance, cmd, inputLine), __exception);
		}
		return __exception;
	}
}
