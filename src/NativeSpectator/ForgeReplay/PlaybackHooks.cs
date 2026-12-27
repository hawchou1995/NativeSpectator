using System;
using System.Collections.Generic;
using System.Reflection;
using HawReplayFoundation;
using HarmonyLib;
using LevelGeneration;

namespace ForgeReplay;

internal static class PlaybackHooks
{
	[HarmonyPatch(typeof(LG_SecurityDoor), "OnDoorIsOpened")]
	private static class DoorRestore
	{
		[HarmonyPrefix]
		private static bool RunGameEvents()
		{
			return !WorldStateSetter.RestoringSecurityDoor;
		}
	}

	[HarmonyPatch]
	private static class DoorObjectiveEvents
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			foreach (MethodInfo declaredMethod in AccessTools.GetDeclaredMethods(typeof(WardenObjectiveManager)))
			{
				if (declaredMethod.IsStatic && declaredMethod.Name == "CheckAndExecuteEventsOnTrigger")
				{
					yield return declaredMethod;
				}
			}
		}

		[HarmonyPrefix]
		private static bool RunGameEvents()
		{
			return !WorldStateSetter.RestoringSecurityDoor;
		}
	}

	[HarmonyPatch]
	private static class FoamAsRecorded
	{
		[HarmonyPatch(typeof(GlueGunProjectile), "CollisionCheck")]
		[HarmonyPrefix]
		private static bool NoLanding(ref bool __result)
		{
			if (!Replayer.Active)
			{
				return true;
			}
			__result = false;
			return false;
		}

		[HarmonyPatch(typeof(GlueGunProjectile), "OnTriggerEnter")]
		[HarmonyPrefix]
		private static bool NoTouch()
		{
			return !Replayer.Active;
		}
	}

	private static readonly LazyPatches Hooks = HawReplayFoundation.Patches.Lazy("NAinfini.ForgeReplay.playback", delegate(Harmony harmony)
	{
		Type[] array = new Type[5]
		{
			typeof(Listening.RoomTone),
			typeof(Listening.EnemyReach),
			typeof(FoamAsRecorded),
			typeof(DoorRestore),
			typeof(DoorObjectiveEvents)
		};
		foreach (Type type in array)
		{
			try
			{
				harmony.CreateClassProcessor(type).Patch();
			}
			catch (Exception ex)
			{
				Plugin.Logger.Error("The replay's " + type.Name + " hook could not be put on, so that part is as the game does it: " + ex.Message);
			}
		}
	});

	internal static void Begin()
	{
		Hooks.Ensure();
	}
}
