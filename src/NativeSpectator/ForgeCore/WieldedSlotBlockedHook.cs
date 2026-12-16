using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(PlayerInventoryBase), "WieldedSlotBlocked", MethodType.Getter)]
internal static class WieldedSlotBlockedHook
{
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(PlayerInventoryBase __instance, ref bool __result)
	{
		if (__result && GameHooks.WieldedSlotBlocked.Released(__instance))
		{
			__result = false;
		}
	}
}
