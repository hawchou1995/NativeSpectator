using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(SentryGunInstance), "OnSpawn")]
internal static class SentrySpawnedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(SentryGunInstance __instance, pGearSpawnData spawnData, out (SentryGunInstance, pGearSpawnData) __state)
	{
		__state = (__instance, spawnData);
		GameHooks.SentrySpawned.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After((SentryGunInstance Sentry, pGearSpawnData Data) __state, bool __runOriginal)
	{
		GameHooks.SentrySpawned.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, (SentryGunInstance Sentry, pGearSpawnData Data) __state)
	{
		if (__exception != null)
		{
			GameHooks.SentrySpawned.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
