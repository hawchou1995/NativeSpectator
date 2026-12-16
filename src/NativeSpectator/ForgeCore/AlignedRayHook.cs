using System;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(Weapon), "CastWeaponRay", new Type[]
{
	typeof(Transform),
	typeof(Weapon.WeaponHitData),
	typeof(Vector3),
	typeof(int)
}, new ArgumentType[]
{
	ArgumentType.Normal,
	ArgumentType.Ref,
	ArgumentType.Normal,
	ArgumentType.Normal
})]
internal static class AlignedRayHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(Transform __0, ref Weapon.WeaponHitData __1, Vector3 __2)
	{
		if (GameHooks.AlignedRay.Active)
		{
			GameHooks.AlignedRay.RunEnter(__0, ref __1, __2);
		}
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(Transform __0, ref Weapon.WeaponHitData __1, Vector3 __2, ref bool __result, bool __runOriginal)
	{
		if (GameHooks.AlignedRay.Active)
		{
			GameHooks.AlignedRay.RunExit(__0, ref __1, __2, ref __result, __runOriginal);
		}
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception)
	{
		if (__exception != null && GameHooks.AlignedRay.Active)
		{
			GameHooks.AlignedRay.RunFaulted();
		}
		return __exception;
	}
}
