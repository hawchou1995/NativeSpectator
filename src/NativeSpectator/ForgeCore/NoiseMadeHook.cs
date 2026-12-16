using System;
using HarmonyLib;

namespace ForgeCore;

[HarmonyPatch(typeof(NoiseManager), "MakeNoise")]
internal static class NoiseMadeHook
{
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static void Before(NM_NoiseData noiseData)
	{
		GameHooks.NoiseMade.RunBefore(noiseData);
	}

	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void After(NM_NoiseData noiseData, bool __runOriginal)
	{
		GameHooks.NoiseMade.RunAfter(noiseData, __runOriginal);
	}

	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	private static Exception? Faulted(Exception? __exception, NM_NoiseData noiseData)
	{
		if (__exception != null)
		{
			GameHooks.NoiseMade.RunFaulted(noiseData, __exception);
		}
		return __exception;
	}
}
