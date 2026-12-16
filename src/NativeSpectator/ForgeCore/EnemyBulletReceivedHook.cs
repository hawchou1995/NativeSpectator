using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(Dam_EnemyDamageBase), "ReceiveBulletDamage")]
internal static class EnemyBulletReceivedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Dam_EnemyDamageBase __instance, pBulletDamageData __0, out (Dam_EnemyDamageBase, pBulletDamageData) __state)
	{
		__state = (__instance, __0);
		GameHooks.EnemyBulletReceived.RunBefore(__state);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After((Dam_EnemyDamageBase Receiver, pBulletDamageData Data) __state, bool __runOriginal)
	{
		GameHooks.EnemyBulletReceived.RunAfter(__state, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, (Dam_EnemyDamageBase Receiver, pBulletDamageData Data) __state)
	{
		if (__exception != null)
		{
			GameHooks.EnemyBulletReceived.RunFaulted(__state, __exception);
		}
		return __exception;
	}
}
