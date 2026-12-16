using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(WardenObjectiveManager), "CheckExpeditionFailed")]
internal static class ExpeditionFailedCheckedHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before()
	{
		GameHooks.ExpeditionFailedChecked.RunBefore(ExpeditionFailedCheck.Shared);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(ref bool __result, bool __runOriginal)
	{
		ExpeditionFailedCheck shared = ExpeditionFailedCheck.Shared;
		bool num = __result;
		bool native = num;
		shared.Result = num;
		shared.Native = native;
		GameHooks.ExpeditionFailedChecked.RunAfter(shared, __runOriginal);
		__result = shared.Result;
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception)
	{
		if (__exception != null)
		{
			GameHooks.ExpeditionFailedChecked.RunFaulted(ExpeditionFailedCheck.Shared, __exception);
		}
		return __exception;
	}
}
