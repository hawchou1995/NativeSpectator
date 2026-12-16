using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(Dam_EnemyDamageBase), "ReceiveExplosionDamage")]
internal static class EnemyExplosionReceivedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Dam_EnemyDamageBase __instance, pExplosionDamageData data)
	{
		GameHooks.EnemyExplosionReceived.RunBefore((__instance, data));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(Dam_EnemyDamageBase __instance, pExplosionDamageData data, bool __runOriginal)
	{
		GameHooks.EnemyExplosionReceived.RunAfter((__instance, data), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, Dam_EnemyDamageBase __instance, pExplosionDamageData data)
	{
		if (__exception != null)
		{
			GameHooks.EnemyExplosionReceived.RunFaulted((__instance, data), __exception);
		}
		return __exception;
	}
}
