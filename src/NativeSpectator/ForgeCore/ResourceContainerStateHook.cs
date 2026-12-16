using System;
using HarmonyLib;
using LevelGeneration;

namespace ForgeCore;

[HarmonyPatch(typeof(LG_ResourceContainer_Sync), "OnStateChange")]
internal static class ResourceContainerStateHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(LG_ResourceContainer_Sync __instance, pResourceContainerItemState newState)
	{
		GameHooks.ResourceContainerState.RunBefore((__instance, newState));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(LG_ResourceContainer_Sync __instance, pResourceContainerItemState newState, bool __runOriginal)
	{
		GameHooks.ResourceContainerState.RunAfter((__instance, newState), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, LG_ResourceContainer_Sync __instance, pResourceContainerItemState newState)
	{
		if (__exception != null)
		{
			GameHooks.ResourceContainerState.RunFaulted((__instance, newState), __exception);
		}
		return __exception;
	}
}
