using System;
using AIGraph;
using Enemies;
using HawReplayFoundation;
using HarmonyLib;
using LevelGeneration;
using UnityEngine;

namespace ForgeReplay;

internal static class Listening
{
	[HarmonyPatch(typeof(DramaManager), "OnPlayerEnterArea")]
	internal static class RoomTone
	{
		private static bool Prefix()
		{
			if (!_entering)
			{
				return !Replayer.Active;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(EnemyAgent), "UpdateSfxLOD")]
	internal static class EnemyReach
	{
		private static void Postfix(EnemyAgent __instance)
		{
			if (!Replayer.Active || !View(out var at))
			{
				return;
			}
			try
			{
				__instance.SfxLOD = (uint)Mathf.Min(99f, Mathf.Pow(Vec.SqrLength(__instance.Position - at), 0.25f));
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("An enemy's sound reach could not be set from the view: " + ex.Message);
			}
		}
	}

	private static bool _entering;

	private static LG_Area? _area;

	private static float _next;

	internal static void Reset()
	{
		_area = null;
	}

	internal static bool View(out Vector3 at)
	{
		FPSCamera fPSCamera = Players.Local?.FPSCamera;
		at = ((fPSCamera == null || fPSCamera.WasCollected) ? default(Vector3) : fPSCamera.transform.position);
		if (fPSCamera != null)
		{
			return !fPSCamera.WasCollected;
		}
		return false;
	}

	internal static void Frame()
	{
		if (HawReplayFoundation.Frame.UnscaledTime < _next)
		{
			return;
		}
		_next = HawReplayFoundation.Frame.UnscaledTime + 0.25f;
		if (!View(out var at) || !Level.CourseNodeAt(at, 1f, out AIG_CourseNode node, out int _))
		{
			return;
		}
		LG_Area lG_Area = node?.m_area;
		if ((object)lG_Area == null || lG_Area == null || (_area != null && !_area.WasCollected && _area.Pointer == lG_Area.Pointer))
		{
			return;
		}
		_area = lG_Area;
		_entering = true;
		try
		{
			DramaManager.OnPlayerEnterArea(lG_Area);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("The room tone at the view could not be started: " + ex.Message);
		}
		finally
		{
			_entering = false;
		}
	}
}
