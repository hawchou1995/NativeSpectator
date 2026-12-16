using System;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(Weapon), "CastWeaponRay", new Type[]
{
	typeof(Transform),
	typeof(Weapon.WeaponHitData),
	typeof(int)
}, new ArgumentType[]
{
	ArgumentType.Normal,
	ArgumentType.Ref,
	ArgumentType.Normal
})]
internal static class MuzzleRayHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Transform __0, ref Weapon.WeaponHitData __1)
	{
		if (GameHooks.MuzzleRay.Active)
		{
			GameHooks.MuzzleRay.RunEnter(__0, ref __1, default(Vector3));
		}
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(Transform __0, ref Weapon.WeaponHitData __1, ref bool __result, bool __runOriginal)
	{
		if (GameHooks.MuzzleRay.Active)
		{
			GameHooks.MuzzleRay.RunExit(__0, ref __1, default(Vector3), ref __result, __runOriginal);
		}
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception)
	{
		if (__exception != null && GameHooks.MuzzleRay.Active)
		{
			GameHooks.MuzzleRay.RunFaulted();
		}
		return __exception;
	}
}
