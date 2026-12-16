using System;
using HarmonyLib;
using SNetwork;

namespace ForgeCore;

internal static class StartPlayingCatchUp
{
	private static bool _held;

	private static bool _due;

	private static pMasterCommand _command;

	private static Action<string>? _notice;

	internal static void Install(Action<string> notice)
	{
		Patches.Ensure("GameEvents.Landing", typeof(StartPlayingCatchUp));
		_notice = notice;
		GameEvents.StateChanged += StateChanged;
		GameEvents.LevelEnded += LevelCleanedUp;
		GameEvents.MasterChanged += MasterChanged;
	}

	[HarmonyPatch(typeof(GS_StopElevatorRide), "OnMasterCommand")]
	[HarmonyPrefix]
	private static void Received(pMasterCommand __0)
	{
		try
		{
			if (__0.type == eMasterCommandType.StartPlaying && !SNet.IsMaster)
			{
				_command = __0;
				_held = true;
				Info("start-playing-deferred", "StartPlaying arrived in StopElevatorRide; it runs once the game enters ReadyToStartLevel.");
			}
		}
		catch (Exception ex)
		{
			Plugin.Logger.Error("start-playing-replay-failed", "Keeping StartPlaying failed: " + ex);
		}
	}

	private static void StateChanged()
	{
		if (_held)
		{
			eGameStateName state = GameEventSources.State;
			switch (state)
			{
			case eGameStateName.ReadyToStartLevel:
				_due = true;
				break;
			default:
				Discard("state " + state);
				break;
			case eGameStateName.StopElevatorRide:
				break;
			}
		}
	}

	internal static void Update()
	{
		if (!_due)
		{
			return;
		}
		try
		{
			if (SNet.IsMaster || GameStateManager.CurrentStateName != eGameStateName.ReadyToStartLevel)
			{
				Discard("host or state changed");
				return;
			}
			_held = (_due = false);
			GameStateManager.CurrentState.OnMasterCommand(_command);
			Info("start-playing-replayed", "StartPlaying handed to ReadyToStartLevel; state is now " + GameStateManager.CurrentStateName.ToString() + ".");
		}
		catch (Exception ex)
		{
			_held = (_due = false);
			Plugin.Logger.Error("start-playing-replay-failed", "Handing StartPlaying to ReadyToStartLevel failed: " + ex);
		}
	}

	private static void LevelCleanedUp()
	{
		Discard("level cleanup");
	}

	private static void MasterChanged()
	{
		Discard("host changed");
	}

	private static void Info(string code, string detail)
	{
		if (Log.Developer)
		{
			_notice?.Invoke(code + ": " + detail);
		}
	}

	private static void Discard(string reason)
	{
		if (_held)
		{
			_held = (_due = false);
			Info("start-playing-discarded", "The kept StartPlaying was dropped (" + reason + ").");
		}
	}
}
