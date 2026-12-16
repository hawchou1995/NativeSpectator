using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(WardenObjectiveManager), "CheckExpeditionSuccess")]
internal static class ExpeditionSuccessCheckHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Before(ref bool __result)
	{
		ExpeditionSuccessResult shared = ExpeditionSuccessResult.Shared;
		bool num = GameHooks.ExpeditionSuccessCheck.Skipped(shared);
		GameHooks.ExpeditionSuccessCheck.RunBefore(shared);
		if (!num)
		{
			return true;
		}
		__result = false;
		return false;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(bool __result, bool __runOriginal)
	{
		ExpeditionSuccessResult shared = ExpeditionSuccessResult.Shared;
		shared.Result = __result;
		GameHooks.ExpeditionSuccessCheck.RunAfter(shared, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception)
	{
		if (__exception != null)
		{
			GameHooks.ExpeditionSuccessCheck.RunFaulted(ExpeditionSuccessResult.Shared, __exception);
		}
		return __exception;
	}
}
