using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch]
internal static class SentryLifecycleHook
{
	private static readonly string[] Methods = new string[7] { "OnGearSpawnComplete", "PickUp", "SyncedPickup", "OnDespawn", "OnDestroy", "OnBackpackCleanupCallback", "CleanUp" };

	private static IEnumerable<MethodBase> TargetMethods()
	{
		string[] methods = Methods;
		foreach (string text in methods)
		{
			yield return AccessTools.DeclaredMethod(typeof(SentryGunInstance), text) ?? throw new MissingMethodException("SentryGunInstance", text);
		}
	}

	internal static SentryStep StepOf(string method)
	{
		return method switch
		{
			"OnGearSpawnComplete" => SentryStep.GearSpawnComplete,
			"PickUp" => SentryStep.PickUp,
			"SyncedPickup" => SentryStep.SyncedPickup,
			"OnDespawn" => SentryStep.Despawn,
			"OnDestroy" => SentryStep.Destroy,
			"OnBackpackCleanupCallback" => SentryStep.BackpackCleanup,
			"CleanUp" => SentryStep.CleanUp,
			_ => throw new ArgumentOutOfRangeException("method", method, "Not a sentry lifecycle method."),
		};
	}

	internal static SentryCall Call(SentryGunInstance sentry, MethodBase method, object[] args)
	{
		SentryStep sentryStep = StepOf(method.Name);
		SentryStep step = sentryStep;
		bool flag = (uint)(sentryStep - 1) <= 1u;
		return new SentryCall(sentry, step, (flag && args.Length != 0) ? (args[0] as PlayerAgent) : null);
	}

	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(SentryGunInstance __instance, MethodBase __originalMethod, object[] __args)
	{
		GameHooks.SentryLifecycle.RunBefore(Call(__instance, __originalMethod, __args));
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(SentryGunInstance __instance, MethodBase __originalMethod, object[] __args, bool __runOriginal)
	{
		GameHooks.SentryLifecycle.RunAfter(Call(__instance, __originalMethod, __args), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, SentryGunInstance __instance, MethodBase __originalMethod, object[] __args)
	{
		if (__exception != null)
		{
			GameHooks.SentryLifecycle.RunFaulted(Call(__instance, __originalMethod, __args), __exception);
		}
		return __exception;
	}
}
