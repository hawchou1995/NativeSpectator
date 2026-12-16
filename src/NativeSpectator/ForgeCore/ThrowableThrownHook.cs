using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ThrowingWeapon), "Throw", new Type[] { typeof(float) })]
internal static class ThrowableThrownHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ThrowingWeapon __instance)
	{
		GameHooks.ThrowableThrown.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ThrowingWeapon __instance, bool __runOriginal)
	{
		GameHooks.ThrowableThrown.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ThrowingWeapon __instance)
	{
		if (__exception != null)
		{
			GameHooks.ThrowableThrown.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
