using System;
using System.Collections.Generic;
using Gear;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(BulletWeapon), "BulletHit")]
internal static class BulletHitHook
{
	private static readonly Stack<BulletHitCall> Pool = new Stack<BulletHitCall>();

	private static void Release(BulletHitCall call)
	{
		call.Reset();
		Pool.Push(call);
	}

	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Before(Weapon.WeaponHitData weaponRayData, bool doDamage, float additionalDis, uint damageSearchID, bool allowDirectionalBonus, ref bool __result, out BulletHitCall __state)
	{
		BulletHitCall bulletHitCall = (__state = ((Pool.Count > 0) ? Pool.Pop() : new BulletHitCall()));
		bulletHitCall.Data = weaponRayData;
		bulletHitCall.DoDamage = doDamage;
		bulletHitCall.AdditionalDistance = additionalDis;
		bulletHitCall.DamageSearchId = damageSearchID;
		bulletHitCall.AllowDirectionalBonus = allowDirectionalBonus;
		GameHooks.BulletHit.RunBefore(bulletHitCall);
		if (!bulletHitCall.Skipped)
		{
			return true;
		}
		__result = bulletHitCall.Result;
		return false;
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(BulletHitCall __state, bool __result, bool __runOriginal)
	{
		__state.Result = __result;
		GameHooks.BulletHit.RunAfter(__state, __runOriginal);
		Release(__state);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, BulletHitCall __state)
	{
		if (__exception != null)
		{
			GameHooks.BulletHit.RunFaulted(__state, __exception);
			Release(__state);
		}
		return __exception;
	}
}
