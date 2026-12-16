using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ResourcePackFirstPerson), "ApplyPack")]
internal static class ResourcePackAppliedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ResourcePackFirstPerson __instance)
	{
		GameHooks.ResourcePackApplied.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ResourcePackFirstPerson __instance, bool __runOriginal)
	{
		GameHooks.ResourcePackApplied.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ResourcePackFirstPerson __instance)
	{
		if (__exception != null)
		{
			GameHooks.ResourcePackApplied.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
