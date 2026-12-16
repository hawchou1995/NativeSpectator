using System;
using AIGraph;
using HarmonyLib;
using UnityEngine;

namespace ForgeCore;

internal static class GeomorphVolumeLookupHook
{
	[HarmonyPatch(typeof(AIG_GeomorphNodeVolume), "TryGetGeomorphVolume")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	private static bool Prefix(eDimensionIndex dimensionIndex, Vector3 pos, ref AIG_GeomorphNodeVolume resultingGeoVolume, ref bool __result, out bool __state)
	{
		__state = true;
		if (StackedVolumes.TryPick(dimensionIndex, pos, out AIG_GeomorphNodeVolume volume))
		{
			resultingGeoVolume = volume;
			__result = true;
			return false;
		}
		try
		{
			if (BorkenCells.AlreadyWritten(dimensionIndex, pos))
			{
				resultingGeoVolume = null;
				__result = false;
				return false;
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-borken-cell-check-failed", "Checking a Borken cell failed: " + ex);
		}
		__state = false;
		return true;
	}

	[HarmonyPatch(typeof(AIG_GeomorphNodeVolume), "TryGetGeomorphVolume")]
	[HarmonyPostfix]
	private static void Postfix(eDimensionIndex dimensionIndex, Vector3 pos, bool __result, bool __state, bool __runOriginal)
	{
		if (__state || __result || !__runOriginal)
		{
			return;
		}
		try
		{
			BorkenCells.Refused(dimensionIndex, pos);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-borken-cell-check-failed", "Checking a Borken cell failed: " + ex);
		}
	}
}
