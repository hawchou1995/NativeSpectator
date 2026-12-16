using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(FPS_Render), "OnPreCull")]
internal static class FirstPersonRenderHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(FPS_Render __instance)
	{
		GameHooks.FirstPersonRender.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(FPS_Render __instance, bool __runOriginal)
	{
		GameHooks.FirstPersonRender.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, FPS_Render __instance)
	{
		if (__exception != null)
		{
			GameHooks.FirstPersonRender.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
