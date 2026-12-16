using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(FirstPersonItemHolder), "LateUpdate")]
internal static class FirstPersonHolderLateUpdateHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(FirstPersonItemHolder __instance)
	{
		GameHooks.FirstPersonHolderLateUpdate.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(FirstPersonItemHolder __instance, bool __runOriginal)
	{
		GameHooks.FirstPersonHolderLateUpdate.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, FirstPersonItemHolder __instance)
	{
		if (__exception != null)
		{
			GameHooks.FirstPersonHolderLateUpdate.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
