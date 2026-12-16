using System;
using HarmonyLib;
using SNetwork;

namespace ForgeCore;

[HarmonyPatch(typeof(SNet_SessionHub), "RemovePlayerFromSession")]
internal static class SessionPlayerRemovedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(SNet_Player __0)
	{
		GameHooks.SessionPlayerRemoved.RunBefore(__0);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(SNet_Player __0, bool __runOriginal)
	{
		GameHooks.SessionPlayerRemoved.RunAfter(__0, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, SNet_Player __0)
	{
		if (__exception != null)
		{
			GameHooks.SessionPlayerRemoved.RunFaulted(__0, __exception);
		}
		return __exception;
	}
}
