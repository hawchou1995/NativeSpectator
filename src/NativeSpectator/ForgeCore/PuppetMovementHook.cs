using System;
using System.Collections.Generic;
using HarmonyLib;
using Player;

namespace ForgeCore;

[HarmonyPatch(typeof(PlayerLocomotion), "UpdateMovementFromSync")]
internal static class PuppetMovementHook
{
	internal static readonly HashSet<IntPtr> Held = new HashSet<IntPtr>();

	private static bool Prefix(PlayerLocomotion __instance)
	{
		if (Held.Count != 0)
		{
			return !Held.Contains(__instance.Pointer);
		}
		return true;
	}
}
