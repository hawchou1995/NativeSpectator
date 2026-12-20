using ChainedPuzzles;
using ForgeCore;
using HarmonyLib;
using UnityEngine;

namespace ForgeUI;

public sealed class GameScan
{
	private int _frame = -1;

	private static bool _installed;

	public bool Active => _frame >= Time.frameCount - 1;

	public int PlayersIn { get; private set; }

	public int PlayersMax { get; private set; }

	public ScanRequirement Requirement { get; private set; }

	public bool LocalIn { get; private set; }

	public bool Alarm { get; private set; }

	public int Version { get; private set; }

	internal GameScan()
	{
	}

	internal static void Install()
	{
		if (!_installed)
		{
			_installed = true;
			ForgeCore.Patches.Lazy("HawChow.NativeSpectator.Core.scan", delegate(Harmony harmony)
			{
				harmony.Patch(AccessTools.Method(typeof(CP_Bioscan_Hud), "Update"), null, new HarmonyMethod(typeof(GameScan), "Updated"));
			}).Ensure();
		}
	}

	private static void Updated(CP_Bioscan_Hud __instance)
	{
		if (__instance.m_visible && __instance.m_isClosestToPlayer)
		{
			GameScan scan = UIKit.Scan;
			scan._frame = Time.frameCount;
			int playersInScan = __instance.m_playersInScan;
			int playersMax = __instance.m_playersMax;
			ScanRequirement scanRequirement = InteractionReading.Requirement((int)__instance.m_playerRequirement);
			bool localPlayerInScan = __instance.m_localPlayerInScan;
			bool hasAlarm = __instance.m_hasAlarm;
			if (playersInScan != scan.PlayersIn || playersMax != scan.PlayersMax || scanRequirement != scan.Requirement || localPlayerInScan != scan.LocalIn || hasAlarm != scan.Alarm)
			{
				scan.PlayersIn = playersInScan;
				scan.PlayersMax = playersMax;
				scan.Requirement = scanRequirement;
				scan.LocalIn = localPlayerInScan;
				scan.Alarm = hasAlarm;
				scan.Version++;
			}
		}
	}
}
