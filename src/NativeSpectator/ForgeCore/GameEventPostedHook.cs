using System;
using GameEvent;
using HarmonyLib;
using Il2CppSystem.Collections.Generic;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(GameEventManager), "PostEvent", new Type[]
{
	typeof(eGameEvent),
	typeof(PlayerAgent),
	typeof(float),
	typeof(string),
	typeof(Dictionary<string, string>)
})]
internal static class GameEventPostedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(eGameEvent __0, PlayerAgent? __1, float __2, string? __3, Dictionary<string, string>? __4)
	{
		GameHooks.GameEventPosted.RunBefore(new GameEventPost(__0, __1, __2, __3, __4));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(eGameEvent __0, PlayerAgent? __1, float __2, string? __3, Dictionary<string, string>? __4, bool __runOriginal)
	{
		GameHooks.GameEventPosted.RunAfter(new GameEventPost(__0, __1, __2, __3, __4), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, eGameEvent __0, PlayerAgent? __1, float __2, string? __3, Dictionary<string, string>? __4)
	{
		if (__exception != null)
		{
			GameHooks.GameEventPosted.RunFaulted(new GameEventPost(__0, __1, __2, __3, __4), __exception);
		}
		return __exception;
	}
}
