using System;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

[HarmonyPatch(typeof(Animator), "CrossFadeInFixedTime", new Type[]
{
	typeof(int),
	typeof(float)
})]
internal static class AnimatorCrossFadedHook
{
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(Animator __instance, int stateHashName, bool __runOriginal)
	{
		GameHooks.AnimatorCrossFaded.RunAfter((__instance, stateHashName), __runOriginal);
	}
}
