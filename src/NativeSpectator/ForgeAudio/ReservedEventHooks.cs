using System;
using Enemies;
using HarmonyLib;
using UnityEngine;

namespace ForgeAudio;

[HarmonyPatch]
[LazyHook(HookGroup.Reserved)]
internal static class ReservedEventHooks
{
	[HarmonyPatch(typeof(EnemyVoice), "PlayVoiceEvent")]
	[HarmonyPrefix]
	private static bool Voice(EnemyVoice __instance, uint __0)
	{
		if (!ReservedEvents.Holds(__0))
		{
			return true;
		}
		if (!__instance.m_enabled)
		{
			return false;
		}
		EnemyAgent owner = __instance.m_owner;
		ReservedEvents.Taken(__0, ((owner != null) ? owner.Sound : null)?.Pointer ?? IntPtr.Zero, default(Vector3), positioned: false);
		return false;
	}

	[HarmonyPatch(typeof(CellSoundPlayer), "Post", new Type[]
	{
		typeof(uint),
		typeof(bool)
	})]
	[HarmonyPrefix]
	private static bool Global(CellSoundPlayer __instance, uint __0, ref uint __result)
	{
		AudioKit.RaiseGameEvent(__0);
		if (!ReservedEvents.Taken(__0, __instance.Pointer, default(Vector3), positioned: false))
		{
			return true;
		}
		__result = 0u;
		return false;
	}

	[HarmonyPatch(typeof(CellSoundPlayer), "Post", new Type[]
	{
		typeof(uint),
		typeof(Vector3)
	})]
	[HarmonyPrefix]
	private static bool At(CellSoundPlayer __instance, uint __0, Vector3 __1, ref uint __result)
	{
		AudioKit.RaiseGameEvent(__0);
		if (!ReservedEvents.Taken(__0, __instance.Pointer, __1, positioned: true))
		{
			return true;
		}
		__result = 0u;
		return false;
	}

	[HarmonyPatch(typeof(CellSound), "Post", new Type[]
	{
		typeof(uint),
		typeof(Vector3)
	})]
	[HarmonyPrefix]
	private static bool StaticAt(uint __0, Vector3 __1, ref ulong __result)
	{
		if (!ReservedEvents.Taken(__0, IntPtr.Zero, __1, positioned: true))
		{
			return true;
		}
		__result = 0uL;
		return false;
	}

	[HarmonyPatch(typeof(CellSound), "PostDelayed")]
	[HarmonyPrefix]
	private static bool Delayed(uint __0, Vector3 __1, ref uint __result)
	{
		if (!ReservedEvents.Taken(__0, IntPtr.Zero, __1, positioned: true))
		{
			return true;
		}
		__result = 0u;
		return false;
	}
}
