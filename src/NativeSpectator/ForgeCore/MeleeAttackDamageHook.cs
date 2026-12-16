using System;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(MeleeWeaponFirstPerson), "DoAttackDamage")]
internal static class MeleeAttackDamageHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Before(MeleeWeaponFirstPerson __instance, MeleeWeaponDamageData data, bool isPush)
	{
		(MeleeWeaponFirstPerson, MeleeWeaponDamageData, bool) call = (__instance, data, isPush);
		bool num = GameHooks.MeleeAttackDamage.Skipped(call);
		GameHooks.MeleeAttackDamage.RunBefore(call);
		return !num;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(MeleeWeaponFirstPerson __instance, MeleeWeaponDamageData data, bool isPush, bool __runOriginal)
	{
		GameHooks.MeleeAttackDamage.RunAfter((__instance, data, isPush), __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, MeleeWeaponFirstPerson __instance, MeleeWeaponDamageData data, bool isPush)
	{
		if (__exception != null)
		{
			GameHooks.MeleeAttackDamage.RunFaulted((__instance, data, isPush), __exception);
		}
		return __exception;
	}
}
