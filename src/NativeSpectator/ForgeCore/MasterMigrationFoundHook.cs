using System;
using HarmonyLib;
using SNetwork;

namespace ForgeCore;

[HarmonyPatch(typeof(SNet_SyncManager), "OnFoundNewMasterDuringMigration")]
internal static class MasterMigrationFoundHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(SNet_SyncManager __instance)
	{
		GameHooks.MasterMigrationFound.RunBefore(__instance);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(SNet_SyncManager __instance, bool __runOriginal)
	{
		GameHooks.MasterMigrationFound.RunAfter(__instance, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, SNet_SyncManager __instance)
	{
		if (__exception != null)
		{
			GameHooks.MasterMigrationFound.RunFaulted(__instance, __exception);
		}
		return __exception;
	}
}
