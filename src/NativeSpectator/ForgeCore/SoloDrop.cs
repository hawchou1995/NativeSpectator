using System;
using CellMenu;
using GTFO.API;
using GameData;
using Globals;
using Il2CppSystem.Collections.Generic;
using LevelGeneration;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeCore;

public static class SoloDrop
{
	private static LevelId _level;

	private static LevelSeeds? _seeds;

	private static int _bots;

	private static bool _injectPressed;

	private static bool _startPressed;

	private static bool _readyPressed;

	private static bool _generationEntered;

	private static bool _keepSlots;

	private const float BotsLimit = 30f;

	private const float RequestLimit = 5f;

	public const float LeaveLimit = 60f;

	private static float _botsWaitFrom;

	private static float _requestedAt;

	private static float _leaveFrom;

	private static ExitScanSettleGate? _exitScan;

	public static SoloDropState State { get; private set; }

	public static string Failure { get; private set; } = "";

	public static void Start(LevelId level, LevelSeeds? seeds = null, int bots = 0)
	{
		SoloDropState state = State;
		if ((state != 0 && (uint)(state - 6) > 1u && state != SoloDropState.Left) || 1 == 0)
		{
			throw new InvalidOperationException("A solo drop is already running (" + State.ToString() + ").");
		}
		if (!level.IsValid)
		{
			throw new ArgumentException("The level is not a valid expedition.", "level");
		}
		if ((bots < 0 || bots > 3) ? true : false)
		{
			throw new ArgumentOutOfRangeException("bots", bots, "Bots fill 0 to 3 of the other slots.");
		}
		Begin(level, seeds, bots, keepSlots: false, SoloDropState.Menu);
	}

	public static void Rejoin(LevelId level)
	{
		SoloDropState state = State;
		if ((state != 0 && (uint)(state - 6) > 1u && state != SoloDropState.Left) || 1 == 0)
		{
			throw new InvalidOperationException("A solo drop is already running (" + State.ToString() + ").");
		}
		if (!level.IsValid)
		{
			throw new ArgumentException("The level is not a valid expedition.", "level");
		}
		if (GameStateManager.CurrentStateName != eGameStateName.Lobby || !SNet.IsInLobby || !SNet.IsMaster)
		{
			throw new InvalidOperationException("Rejoin starts from a lobby this machine hosts.");
		}
		if (Players.OtherHumanInLobby())
		{
			throw new InvalidOperationException("Another human is in the lobby.");
		}
		Begin(level, null, 0, keepSlots: true, SoloDropState.Lobby);
	}

	public static void Leave()
	{
		SoloDropState state = State;
		if ((state != 0 && (uint)(state - 6) > 1u && state != SoloDropState.Left) || 1 == 0)
		{
			throw new InvalidOperationException("A solo drop is already running (" + State.ToString() + ").");
		}
		eGameStateName currentStateName = GameStateManager.CurrentStateName;
		if ((uint)((int)currentStateName - 4) <= (uint)eGameStateName.Startup)
		{
			throw new InvalidOperationException("The game is not in an expedition.");
		}
		if (!SNet.IsInLobby || !SNet.IsMaster)
		{
			throw new InvalidOperationException("This machine does not host the expedition.");
		}
		if (Players.OtherHumanInLobby())
		{
			throw new InvalidOperationException("Another human is in the lobby.");
		}
		Unhook();
		_level = default(LevelId);
		Failure = "";
		_leaveFrom = Time.realtimeSinceStartup;
		State = SoloDropState.Leaving;
		if ((currentStateName == eGameStateName.AfterLevel || (uint)((int)currentStateName - 14) <= (uint)eGameStateName.Offline) ? true : false)
		{
			return;
		}
		if (currentStateName == eGameStateName.InLevel)
		{
			try
			{
				_exitScan = ExitScanSettleGate.Begin();
				return;
			}
			catch (Exception ex)
			{
				Fail(ex.Message, ex.ToString());
				return;
			}
		}
		EndExpedition(currentStateName);
	}

	private static void EndExpedition(eGameStateName state)
	{
		if (SNet.Sync == null || !SNet.Sync.SessionCommand(eSessionCommandType.TryEndPlaying))
		{
			Fail("The game refused to end the expedition in state " + state.ToString() + ".");
		}
	}

	private static void FollowLeave()
	{
		eGameStateName currentStateName = GameStateManager.CurrentStateName;
		if (currentStateName != eGameStateName.InLevel)
		{
			_exitScan = null;
		}
		if (_exitScan != null)
		{
			try
			{
				if (Players.OtherHumanInLobby())
				{
					Fail("Another human entered the lobby.");
					return;
				}
				if (_exitScan.ReadyToQuit())
				{
					_exitScan = null;
					EndExpedition(currentStateName);
				}
			}
			catch (Exception ex)
			{
				Fail(ex.Message, ex.ToString());
			}
		}
		if (currentStateName == eGameStateName.NoLobby || (currentStateName == eGameStateName.Lobby && Builder.CurrentFloor == null))
		{
			State = SoloDropState.Left;
		}
		else if (Time.realtimeSinceStartup - _leaveFrom > 60f)
		{
			Fail("The game did not reach the lobby within " + 60f + " s of ending the expedition; it is in " + currentStateName.ToString() + ".");
		}
	}

	private static void Begin(LevelId level, LevelSeeds? seeds, int bots, bool keepSlots, SoloDropState first)
	{
		_level = level;
		_seeds = seeds;
		_bots = bots;
		_keepSlots = keepSlots;
		Failure = "";
		_injectPressed = (_startPressed = (_readyPressed = (_generationEntered = false)));
		_botsWaitFrom = -1f;
		State = first;
		LevelAPI.OnBuildStart -= VerifyBuilder;
		LevelAPI.OnBuildStart += VerifyBuilder;
		EventAPI.OnGameStateChanged -= GameState;
		EventAPI.OnGameStateChanged += GameState;
	}

	public static void Cancel()
	{
		SoloDropState state = State;
		if ((state != 0 && (uint)(state - 6) > 1u && state != SoloDropState.Left) || 1 == 0)
		{
			Unhook();
			State = SoloDropState.Idle;
		}
	}

	internal static void Tick()
	{
		if (State == SoloDropState.Requested)
		{
			CheckRequest();
			return;
		}
		if (State == SoloDropState.Leaving)
		{
			FollowLeave();
			return;
		}
		SoloDropState state = State;
		if ((state == SoloDropState.Idle || (uint)(state - 6) <= 1u || state == SoloDropState.Left) ? true : false)
		{
			return;
		}
		try
		{
			if (SNet.IsInLobby)
			{
				if (State != SoloDropState.Lobby && !SNet.IsMaster)
				{
					throw new InvalidOperationException("Solo host authority was lost.");
				}
				if (Players.OtherHumanInLobby())
				{
					throw new InvalidOperationException("Another human entered the lobby.");
				}
			}
			switch (State)
			{
			case SoloDropState.Menu:
				Menu();
				break;
			case SoloDropState.Lobby:
				if (GameStateManager.CurrentStateName == eGameStateName.Lobby && SNet.IsInLobby && SNet.IsMaster)
				{
					SNet_Player localPlayer = SNet.LocalPlayer;
					if ((object)localPlayer != null && localPlayer.IsInSlot && ArrangeSlots(botsJoined: false))
					{
						RundownManager.MasterSelectActiveExpedition(eRundownKey.Local, (eRundownTier)_level.Tier, _level.Index, RundownManager.GetLocalRundownKey(_level.RundownId), _level.RundownId);
						GuiManager.MainMenuLayer.ChangePage(eCM_MenuPage.CMP_LOADOUT);
						State = SoloDropState.Select;
					}
				}
				break;
			case SoloDropState.Select:
				if (ArrangeSlots(botsJoined: false) && ActiveMatches() && !(CM_PageLoadout.Current == null) && GuiManager.MainMenuLayer.m_currentPageEnum == eCM_MenuPage.CMP_LOADOUT)
				{
					ApplySeeds();
					State = SoloDropState.Ready;
				}
				break;
			case SoloDropState.Ready:
			{
				if (!ActiveMatches())
				{
					throw new InvalidOperationException("The selected expedition changed before the drop.");
				}
				if (GameStateManager.CurrentStateName != eGameStateName.Lobby)
				{
					throw new InvalidOperationException("The game left the lobby before the drop request.");
				}
				if (!ArrangeSlots(botsJoined: true))
				{
					break;
				}
				CM_PageLoadout current = CM_PageLoadout.Current;
				if (current == null)
				{
					break;
				}
				if (!GameStateManager.IsReady)
				{
					if (!_readyPressed)
					{
						CM_TimedButton readyButton = current.m_readyButton;
						if ((object)readyButton != null && readyButton.m_collider?.enabled == true)
						{
							_readyPressed = true;
							current.OnReadyButtonClicked();
						}
					}
				}
				else
				{
					if (!GameStateManager.IsEveryoneReady(excludeMaster: false))
					{
						break;
					}
					CM_TimedButton dropButton = current.m_dropButton;
					if ((object)dropButton != null && dropButton.m_collider?.enabled == true)
					{
						VerifySeeds();
						if (BotsSettled())
						{
							State = SoloDropState.Requested;
							_requestedAt = Time.realtimeSinceStartup;
							current.EXT_StartExpedition();
						}
					}
				}
				break;
			}
			}
		}
		catch (Exception ex)
		{
			Fail(ex.Message, ex.ToString());
		}
	}

	private static bool BotsSettled()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		PlayerManager current = PlayerManager.Current;
		bool flag = current != null;
		List<SNet_Player> lobbyPlayers = SNet.LobbyPlayers;
		if (flag && lobbyPlayers != null)
		{
			for (int i = 0; i < lobbyPlayers.Count; i++)
			{
				if (lobbyPlayers[i] != null && lobbyPlayers[i].IsBot && !lobbyPlayers[i].HasPlayerAgent)
				{
					flag = false;
				}
			}
		}
		if (flag)
		{
			current.m_playerMissingTime = -1f;
			return true;
		}
		if (_botsWaitFrom < 0f)
		{
			_botsWaitFrom = realtimeSinceStartup;
		}
		else if (realtimeSinceStartup - _botsWaitFrom > 30f)
		{
			throw new InvalidOperationException("The lobby's bots did not settle in " + 30f + " s, the game would refuse the drop: " + Lobby() + ".");
		}
		return false;
	}

	private static void CheckRequest()
	{
		if (!_generationEntered && GameStateManager.CurrentStateName == eGameStateName.Lobby && !(Time.realtimeSinceStartup - _requestedAt <= 5f))
		{
			Fail("The game was asked for the drop and stayed in the lobby for " + 5f + " s: " + Lobby() + ".");
		}
	}

	private static string Lobby()
	{
		string text = "host " + SNet.IsMaster + ", in lobby";
		List<SNet_Player> lobbyPlayers = SNet.LobbyPlayers;
		if (lobbyPlayers != null)
		{
			for (int i = 0; i < lobbyPlayers.Count; i++)
			{
				if (lobbyPlayers[i] != null)
				{
					text = text + " " + lobbyPlayers[i].NickName + (lobbyPlayers[i].IsBot ? (" (bot, agent " + lobbyPlayers[i].HasPlayerAgent + ")") : "");
				}
			}
		}
		return text;
	}

	private static void Menu()
	{
		if (!SNet.IsInLobby)
		{
			SNet_Player localPlayer = SNet.LocalPlayer;
			if ((object)localPlayer == null || !localPlayer.IsInSessionHub)
			{
				MainMenuGuiLayer mainMenuLayer = GuiManager.MainMenuLayer;
				CM_PageIntro cM_PageIntro = mainMenuLayer?.PageIntro;
				if (!_injectPressed && cM_PageIntro != null && mainMenuLayer.m_currentPageEnum == eCM_MenuPage.CMP_INTRO && cM_PageIntro.m_step == CM_IntroStep.WaitForInject && cM_PageIntro.m_startupLoaded && cM_PageIntro.m_sharedLoaded && cM_PageIntro.m_enemiesLoaded && RundownManager.RundownProgressionReady)
				{
					_injectPressed = true;
					cM_PageIntro.EXT_PressInject(0);
				}
				if (mainMenuLayer != null && mainMenuLayer.m_currentPageEnum == eCM_MenuPage.CMP_START && mainMenuLayer.PageStart.m_ready && !_startPressed)
				{
					_startPressed = true;
					mainMenuLayer.PageStart.EXT_PressStart();
				}
				bool flag = mainMenuLayer == null || RundownManager.Current == null || !RundownManager.RundownProgressionReady;
				eCM_MenuPage currentPageEnum;
				if (!flag)
				{
					currentPageEnum = mainMenuLayer.m_currentPageEnum;
					bool flag2 = ((currentPageEnum == eCM_MenuPage.CMP_NONE || (uint)(currentPageEnum - 6) <= 1u) ? true : false);
					flag = flag2;
				}
				if (flag || GameStateManager.CurrentStateName != eGameStateName.NoLobby)
				{
					return;
				}
				currentPageEnum = mainMenuLayer.m_currentPageEnum;
				if ((uint)(currentPageEnum - 8) > 1u)
				{
					mainMenuLayer.ChangePage(eCM_MenuPage.CMP_RUNDOWN_NEW);
					return;
				}
				if (Global.UseLocalRundownOverride)
				{
					throw new InvalidOperationException("The local rundown override is on; the active rundown cannot be selected.");
				}
				RequireExpedition();
				Global.RundownIdToLoad = _level.RundownId;
				State = SoloDropState.Lobby;
				SNet.SessionHub.CreateHub(LobbyType.Private);
				return;
			}
		}
		throw new InvalidOperationException("A lobby or session already exists; the drop cannot take it over.");
	}

	public static SoloDropRefusal Check(LevelId level, int bots = 0)
	{
		RundownDataBlock block = GameDataBlockBase<RundownDataBlock>.GetBlock(level.RundownId);
		if (block == null)
		{
			return SoloDropRefusal.RundownMissing;
		}
		if (!level.IsValid)
		{
			return SoloDropRefusal.LevelMissing;
		}
		List<ExpeditionInTierData> list = (new List<ExpeditionInTierData>[5] { block.TierA, block.TierB, block.TierC, block.TierD, block.TierE })[level.Tier - 1];
		ExpeditionInTierData expeditionInTierData = ((list != null && level.Index < list.Count) ? list[level.Index] : null);
		if (expeditionInTierData == null || !expeditionInTierData.Enabled || expeditionInTierData.LevelLayoutData == 0)
		{
			return SoloDropRefusal.LevelMissing;
		}
		if (bots <= 0 || !expeditionInTierData.IsSinglePlayer)
		{
			return SoloDropRefusal.None;
		}
		return SoloDropRefusal.NoBots;
	}

	private static void RequireExpedition()
	{
		SoloDropRefusal soloDropRefusal = Check(_level, _bots);
		if (soloDropRefusal != 0)
		{
			throw new InvalidOperationException("Expedition " + _level.Coordinate + " cannot start: " + soloDropRefusal.ToString() + ".");
		}
	}

	private static bool ActiveMatches()
	{
		pActiveExpedition activeExpeditionData = RundownManager.GetActiveExpeditionData();
		if (Global.RundownIdToLoad == _level.RundownId && activeExpeditionData.rundownType == eRundownKey.Local && RundownManager.ActiveRundownKey == RundownManager.GetLocalRundownKey(_level.RundownId) && activeExpeditionData.tier == (eRundownTier)_level.Tier && activeExpeditionData.expeditionIndex == _level.Index)
		{
			return RundownManager.ActiveExpedition != null;
		}
		return false;
	}

	private static void ApplySeeds()
	{
		LevelSeeds? seeds = _seeds;
		if (seeds.HasValue)
		{
			LevelSeeds valueOrDefault = seeds.GetValueOrDefault();
			pActiveExpedition activeExpeditionData = RundownManager.GetActiveExpeditionData();
			activeExpeditionData.hostIDSeed = valueOrDefault.HostIdSeed;
			activeExpeditionData.sessionSeed = valueOrDefault.SessionSeed;
			if (!RundownManager.Current.TrySetActiveExpedition(activeExpeditionData))
			{
				throw new InvalidOperationException("The game's expedition setter rejected the seeds.");
			}
			RundownManager.ActiveExpedition.Seeds.BuildSeed = valueOrDefault.BuildSeed;
			VerifySeeds();
		}
	}

	private static void VerifySeeds()
	{
		if (!ActiveMatches())
		{
			throw new InvalidOperationException("The active expedition is not the requested one.");
		}
		LevelSeeds? seeds = _seeds;
		if (seeds.HasValue)
		{
			LevelSeeds valueOrDefault = seeds.GetValueOrDefault();
			pActiveExpedition activeExpeditionData = RundownManager.GetActiveExpeditionData();
			ExpeditionInTierData activeExpedition = RundownManager.ActiveExpedition;
			activeExpedition.GetSeeds(out var hostIDSeed, out var sessionSeed);
			if (activeExpeditionData.hostIDSeed != valueOrDefault.HostIdSeed || activeExpeditionData.sessionSeed != valueOrDefault.SessionSeed || hostIDSeed != valueOrDefault.HostIdSeed || sessionSeed != valueOrDefault.SessionSeed || activeExpedition.Seeds.BuildSeed != valueOrDefault.BuildSeed)
			{
				throw new InvalidOperationException("The game read the seeds back differently: build " + activeExpedition.Seeds.BuildSeed + ", host " + hostIDSeed + ", session " + sessionSeed + ".");
			}
		}
	}

	private static bool ArrangeSlots(bool botsJoined)
	{
		if (_keepSlots)
		{
			List<SNet_Player> lobbyPlayers = SNet.LobbyPlayers;
			if (lobbyPlayers != null && lobbyPlayers.Count == 1)
			{
				SNet_Player sNet_Player = lobbyPlayers[0];
				if ((object)sNet_Player != null && sNet_Player.IsLocal)
				{
					return SNet.LocalPlayer?.IsInSlot ?? false;
				}
			}
			return false;
		}
		int num = 0;
		bool flag = false;
		bool flag2 = true;
		int num2 = 0;
		bool flag3 = false;
		for (int i = 0; i < SNet.Slots.PlayerSlots.Length; i++)
		{
			SNet_Player playerInSlot = SNet.Slots.GetPlayerInSlot(i);
			if ((object)playerInSlot != null && playerInSlot.IsLocal)
			{
				flag = true;
				continue;
			}
			if (playerInSlot != null && !playerInSlot.IsBot)
			{
				throw new InvalidOperationException("Another human occupies a player slot.");
			}
			bool flag4 = num++ < _bots;
			SNet_PlayerSlotManager.SlotPermission slotPermission = ((!flag4) ? SNet_PlayerSlotManager.SlotPermission.Forbidden : SNet_PlayerSlotManager.SlotPermission.Bot);
			if (SNet.Slots.GetSlotPermission(i) != slotPermission)
			{
				SNet.Slots.SetSlotPermission(i, slotPermission);
				if (SNet.Slots.GetSlotPermission(i) != slotPermission)
				{
					throw new InvalidOperationException("Slot " + i + " did not become " + slotPermission.ToString() + ".");
				}
			}
			if (!(playerInSlot == null))
			{
				if (!flag4)
				{
					flag3 = true;
					continue;
				}
				num2++;
				flag2 &= playerInSlot.IsInSlot && playerInSlot.HasPlayerAgent && PlayerBackpackManager.GetBackpack(playerInSlot) != null;
			}
		}
		List<SNet_Player> lobbyPlayers2 = SNet.LobbyPlayers;
		if (!flag3 && lobbyPlayers2 != null && lobbyPlayers2.Count == 1)
		{
			SNet_Player sNet_Player2 = lobbyPlayers2[0];
			if ((object)sNet_Player2 != null && sNet_Player2.IsLocal)
			{
				if (flag)
				{
					if (botsJoined)
					{
						return num2 == _bots && flag2;
					}
					return true;
				}
				return false;
			}
		}
		return false;
	}

	private static void VerifyBuilder()
	{
		if (State != SoloDropState.Requested)
		{
			return;
		}
		LevelSeeds? seeds = _seeds;
		if (seeds.HasValue)
		{
			LevelSeeds valueOrDefault = seeds.GetValueOrDefault();
			if (Builder.BuildSeed != (uint)valueOrDefault.BuildSeed || Builder.HostIDSeedRandom?.Seed != valueOrDefault.HostIdSeed || Builder.SessionSeedRandom?.Seed != valueOrDefault.SessionSeed)
			{
				Fail("The builder generates with other seeds than requested: build " + Builder.BuildSeed + ", host " + Builder.HostIDSeedRandom?.Seed + ", session " + Builder.SessionSeedRandom?.Seed + ".");
			}
		}
	}

	private static void GameState(eGameStateName previous, eGameStateName next)
	{
		if (State == SoloDropState.Requested)
		{
			if ((uint)((int)next - 4) > (uint)eGameStateName.Startup)
			{
				_generationEntered = true;
			}
			else if (_generationEntered)
			{
				Fail("The drop returned to " + next.ToString() + "; it is not retried.");
			}
			if (next == eGameStateName.InLevel)
			{
				State = SoloDropState.InLevel;
				Unhook();
			}
		}
	}

	private static void Fail(string reason, string? detail = null)
	{
		if (State != SoloDropState.Failed)
		{
			Failure = reason;
			State = SoloDropState.Failed;
			Unhook();
			Plugin.Logger.Error("core-solo-drop-failed", "Solo drop of " + _level.Coordinate + " failed: " + (detail ?? reason));
		}
	}

	private static void Unhook()
	{
		_exitScan = null;
		LevelAPI.OnBuildStart -= VerifyBuilder;
		EventAPI.OnGameStateChanged -= GameState;
	}
}
