using System;
using HarmonyLib;
using LevelGeneration;

namespace ForgeCore;

[HarmonyPatch(typeof(Builder), "OnLevelCleanup")]
internal static class LevelCleanupHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before()
	{
		GameHooks.LevelCleanup.RunBefore(default(NoCall));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(bool __runOriginal)
	{
		GameHooks.LevelCleanup.RunAfter(default(NoCall), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception)
	{
		if (__exception != null)
		{
			GameHooks.LevelCleanup.RunFaulted(default(NoCall), __exception);
		}
		return __exception;
	}
}
