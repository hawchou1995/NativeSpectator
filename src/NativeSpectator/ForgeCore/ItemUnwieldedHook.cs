using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(ItemEquippable), "OnUnWield")]
internal static class ItemUnwieldedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(ItemEquippable __instance)
	{
		GameHooks.ItemUnwielded.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ItemEquippable __instance, bool __runOriginal)
	{
		GameHooks.ItemUnwielded.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, ItemEquippable __instance)
	{
		if (__exception != null)
		{
			GameHooks.ItemUnwielded.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
