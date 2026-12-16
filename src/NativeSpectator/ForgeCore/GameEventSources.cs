using System;
using GTFO.API;
using Il2CppSystem;
using SNetwork;

namespace ForgeCore;

internal static class GameEventSources
{
	private static Il2CppSystem.Action? _session;

	internal static eGameStateName State { get; private set; }

	internal static bool InLevel => State == eGameStateName.InLevel;

	internal static bool Landed
	{
		get
		{
			eGameStateName state = State;
			if (state == eGameStateName.StopElevatorRide || state == eGameStateName.InLevel)
			{
				return true;
			}
			return false;
		}
	}

	internal static void Start()
	{
		GameEvents.NeedLanguage = delegate
		{
			Patches.Ensure("GameEvents.Language", typeof(LanguageHooks));
		};
		GameEvents.NeedLocalPlayerDown = delegate
		{
			LocalPlayerDownHooks.Ensure();
		};
		GameEvents.NeedExpeditionSelected = delegate
		{
			Patches.Ensure("GameEvents.ExpeditionSelected", typeof(ExpeditionSelectedHooks));
		};
		EventAPI.OnGameStateChanged += StateChanged;
		State = GameStateManager.CurrentStateName;
		GameEvents.SeedLobby(State == eGameStateName.Lobby);
		_session = (System.Action)ReadMaster;
		SNet_Events.OnMasterChanged += _session;
		SNet_Events.OnResetSessionEvent += _session;
		SNet_Events.OnPlayerJoin += _session;
		SNet_Events.OnPlayerLeave += _session;
		GameHooks.SessionPlayerAdded.After(delegate(SNet_Player player, bool _)
		{
			Listed(player, added: true);
		});
		GameHooks.SessionPlayerRemoved.After(delegate(SNet_Player player, bool _)
		{
			Listed(player, added: false);
		});
		GameHooks.MasterFound.After(delegate
		{
			ReadMaster();
		});
		GameHooks.MasterMigrationFound.After(delegate
		{
			GameEvents.NoteMasterMigrated();
		});
		LevelAPI.OnLevelCleanup += delegate
		{
			Net.Node.NoteWorld(NetWorldReason.Cleanup);
			GameEvents.NoteLevelEnded();
		};
		EventAPI.OnCheckpointReached += GameEvents.NoteCheckpointReached;
		EventAPI.OnCheckpointReloaded += delegate
		{
			Net.Node.NoteWorld(NetWorldReason.Checkpoint);
			Checkpoint.NoteReloaded();
		};
	}

	private static void Listed(SNet_Player? player, bool added)
	{
		if (player != null)
		{
			Players.NoteSession(new SessionPlayer(player.Lookup, player.IsBot, player.IsLocal), added);
		}
		if (player == null || player.IsBot || player.IsLocal)
		{
			Net.Node.NoteSession();
		}
		else if (added)
		{
			Net.Node.NotePlayerAdded(player.Lookup);
		}
		else
		{
			Net.Node.NotePlayerRemoved(player.Lookup);
		}
	}

	private static void StateChanged(eGameStateName oldState, eGameStateName newState)
	{
		State = newState;
		GameEvents.NoteLobby(newState == eGameStateName.Lobby);
		GameEvents.NoteState();
	}

	private static void ReadMaster()
	{
		Net.Node.NoteSession();
		try
		{
			bool localChanged = Session.NoteLocal(SNet.LocalPlayer?.Lookup ?? 0);
			GameEvents.NoteMaster(SNet.Master?.Lookup ?? 0, localChanged, delegate
			{
				Net.Node.Settle();
			});
		}
		catch (System.Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-reading-session-host-failed", "Reading the session host failed: " + ex);
		}
	}
}
