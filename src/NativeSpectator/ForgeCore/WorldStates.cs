using System;
using System.Collections.Generic;
using AIGraph;
using ChainedPuzzles;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;
using LevelGeneration;
using Player;
using UnityEngine;

namespace ForgeCore;

public static class WorldStates
{
	public const uint NoFogId = 21u;

	private static readonly Il2CppSystem.Action<int> NoPuzzleDone = (System.Action<int>)delegate
	{
	};

	private static Il2CppSystem.Collections.Generic.List<PlayerAgent>? NoPlayers;

	private static Il2CppStructArray<bool>? NoItems;

	private static void Settle(GameObject root, bool instant)
	{
		foreach (Animator componentsInChild in root.GetComponentsInChildren<Animator>(includeInactive: true))
		{
			componentsInChild.cullingMode = AnimatorCullingMode.AlwaysAnimate;
			if (instant && componentsInChild.isActiveAndEnabled)
			{
				componentsInChild.Update(10f);
			}
		}
	}

	public static void Door(LG_SecurityDoor door, eDoorStatus status, bool instant)
	{
		door.OnSyncDoorStatusChange(DoorState(status, instant), instant);
		Settle(door.gameObject, instant);
	}

	public static void Door(LG_WeakDoor door, eDoorStatus status, bool instant)
	{
		bool flag = status == eDoorStatus.Destroyed;
		if (flag && !instant)
		{
			door.OnSyncDoorGotDestroyed(door.m_healthMax, sourceZPos: false, isDropinState: false, null);
		}
		door.OnSyncDoorStateChange(DoorState(status, instant || flag), instant || flag);
		Settle(door.gameObject, instant || flag);
	}

	public static void Generator(LG_PowerGenerator_Core generator, ePowerGeneratorStatus status, bool instant)
	{
		generator.OnStateChange(new pPowerGeneratorState
		{
			status = ((status == ePowerGeneratorStatus.Powered) ? ePowerGeneratorStatus.UnPowered : ePowerGeneratorStatus.Powered)
		}, new pPowerGeneratorState
		{
			status = status
		}, instant);
	}

	public static void Item(LG_PickupItem_Sync item, ePickupItemStatus status, bool instant, Vector3? place = null)
	{
		pPickupItemState currentState = item.GetCurrentState();
		currentState.status = status;
		if (place.HasValue)
		{
			Vector3 valueOrDefault = place.GetValueOrDefault();
			pPickupPlacement placement = currentState.placement;
			placement.position = valueOrDefault;
			placement.droppedOnFloor = true;
			if (Level.CourseNodeAt(valueOrDefault, 1f, out AIG_CourseNode node, out int _) && node != null)
			{
				pCourseNode node2 = default(pCourseNode);
				node2.Set(node);
				placement.node = node2;
			}
			currentState.placement = placement;
		}
		item.OnStateChange(item.GetCurrentState(), currentState, instant);
	}

	public static bool Fog(uint fogId)
	{
		if (EnvironmentStateManager.Current == null)
		{
			return false;
		}
		EnvironmentStateManager.SetFogSettingsLocal(fogId);
		return true;
	}

	public static bool ClearFog()
	{
		return Fog(21u);
	}

	public static uint CurrentFog()
	{
		return EnvironmentStateManager.GetCurrentFogID(eDimensionIndex.Reality);
	}

	public static bool ZoneLights(byte[][][] modes, bool instant)
	{
		EnvironmentStateManager current = EnvironmentStateManager.Current;
		if (current == null || current.m_stateReplicator == null)
		{
			return false;
		}
		pEnvironmentState state = current.m_stateReplicator.State;
		Il2CppReferenceArray<pEnvironmentLightStateDimension> dimensionLightState = state.DimensionLightState;
		if (dimensionLightState == null)
		{
			return false;
		}
		System.Collections.Generic.List<(Il2CppStructArray<byte>, byte[])> list = new System.Collections.Generic.List<(Il2CppStructArray<byte>, byte[])>();
		for (int i = 0; i < dimensionLightState.Length && i < modes.Length; i++)
		{
			Il2CppReferenceArray<pEnvironmentLightStateLayer> layerLightState = dimensionLightState[i].LayerLightState;
			if (layerLightState == null)
			{
				continue;
			}
			for (int j = 0; j < layerLightState.Length && j < modes[i].Length; j++)
			{
				Il2CppStructArray<byte> zoneLightsState = layerLightState[j].ZoneLightsState;
				if (zoneLightsState != null)
				{
					list.Add((zoneLightsState, Il2CppArrays.ToManaged(zoneLightsState)));
					for (int k = 0; k < zoneLightsState.Length && k < modes[i][j].Length; k++)
					{
						zoneLightsState[k] = modes[i][j][k];
					}
				}
			}
		}
		try
		{
			EnvironmentStateManager.UpdateAllLightModes(state, instant);
		}
		finally
		{
			foreach (var item3 in list)
			{
				Il2CppStructArray<byte> item = item3.Item1;
				byte[] item2 = item3.Item2;
				for (int l = 0; l < item2.Length; l++)
				{
					item[l] = item2[l];
				}
			}
		}
		return true;
	}

	public static void LevelFog()
	{
		if (EnvironmentStateManager.Current != null)
		{
			EnvironmentStateManager.InstantUpdateEnvironmentSettings();
		}
	}

	public static void Puzzle(ChainedPuzzleInstance puzzle, eChainedPuzzleStatus status, bool instant)
	{
		pChainedPuzzleState pChainedPuzzleState = default(pChainedPuzzleState);
		pChainedPuzzleState.status = status;
		pChainedPuzzleState.isActive = status == eChainedPuzzleStatus.Active;
		pChainedPuzzleState.isSolved = status == eChainedPuzzleStatus.Solved;
		pChainedPuzzleState pChainedPuzzleState2 = pChainedPuzzleState;
		puzzle.OnStateChange(pChainedPuzzleState2, pChainedPuzzleState2, instant);
		if (instant && status != eChainedPuzzleStatus.Active)
		{
			Silence(puzzle.m_sound);
		}
	}

	private static void Silence(CellSoundPlayer? sound)
	{
		sound?.Stop();
	}

	public static void Scan(CP_Bioscan_Core scan, eBioscanStatus status, float progress, bool instant)
	{
		scan.OnSyncStateChange(status, progress, NoPlayers ?? (NoPlayers = new Il2CppSystem.Collections.Generic.List<PlayerAgent>()), 0, NoItems ?? (NoItems = new Il2CppStructArray<bool>(0L)), instant);
	}

	public static void Scan(CP_Bioscan_Core scan, eBioscanStatus status, float progress, Il2CppSystem.Collections.Generic.List<PlayerAgent> inside, int needed, bool instant)
	{
		scan.OnSyncStateChange(status, progress, inside, needed, NoItems ?? (NoItems = new Il2CppStructArray<bool>(0L)), instant);
		bool flag = instant;
		if (flag)
		{
			bool flag2 = (uint)((int)status - 2) <= (uint)eBioscanStatus.SplineReveal;
			flag = flag2;
		}
		if (flag)
		{
			PathDrawn(scan.m_spline);
		}
		if (instant && status != eBioscanStatus.Scanning)
		{
			Silence(scan.m_sound);
		}
	}

	public static bool Cluster(CP_Cluster_Core cluster, eClusterStatus status, float progress, bool instant)
	{
		if (cluster.m_sync == null || cluster.m_spline == null || cluster.m_childCores == null)
		{
			return false;
		}
		Il2CppSystem.Action<int> onPuzzleDone = cluster.OnPuzzleDone;
		cluster.OnPuzzleDone = NoPuzzleDone;
		try
		{
			cluster.OnSyncStateChange(status, progress, instant);
		}
		finally
		{
			cluster.OnPuzzleDone = onPuzzleDone;
		}
		if (instant && status == eClusterStatus.ClusterActive)
		{
			PathDrawn(cluster.m_spline);
		}
		return true;
	}

	private static void PathDrawn(iChainedPuzzleHolopathSpline? spline)
	{
		CP_Holopath_Spline cP_Holopath_Spline = spline?.TryCast<CP_Holopath_Spline>();
		if ((object)cP_Holopath_Spline != null)
		{
			cP_Holopath_Spline.SetVisible(vis: false);
			HolopathReveal(cP_Holopath_Spline, instant: true);
		}
	}

	public static void WeakLock(LG_WeakLock weakLock, eWeakLockStatus status, bool open, bool instant)
	{
		weakLock.OnSyncStatusChanged(status, open, instant);
	}

	public static void Disinfection(LG_DisinfectionStation station, eDisinfectionStationStatus oldStatus, eDisinfectionStationStatus newStatus)
	{
		station.SyncStatusChanged(oldStatus, newStatus);
	}

	public static void Container(LG_ResourceContainer_Sync container, eResourceContainerStatus status, bool instant)
	{
		pResourceContainerItemState pResourceContainerItemState = default(pResourceContainerItemState);
		pResourceContainerItemState.status = ((status == eResourceContainerStatus.Open) ? eResourceContainerStatus.Closed : eResourceContainerStatus.Open);
		pResourceContainerItemState oldState = pResourceContainerItemState;
		container.OnStateChange(oldState, new pResourceContainerItemState
		{
			status = status
		}, instant);
		Settle(container.gameObject, instant);
	}

	public static void Reactor(LG_WardenObjective_Reactor reactor, eReactorStatus status, float progress, bool instant)
	{
		pReactorState pReactorState = default(pReactorState);
		pReactorState.status = ((status != eReactorStatus.Active_Idle) ? eReactorStatus.Active_Idle : eReactorStatus.Inactive_Idle);
		pReactorState oldState = pReactorState;
		reactor.OnStateChange(oldState, new pReactorState
		{
			status = status,
			stateProgress = progress
		}, instant);
	}

	public static bool TerminalState(LG_ComputerTerminal terminal, TERM_State state, PlayerAgent? user)
	{
		if ((uint)state > 2u)
		{
			return false;
		}
		terminal.SyncChangeState(state, user);
		return true;
	}

	public static void TerminalPrint(LG_ComputerTerminal terminal, TerminalLineType? type, string line, float wait)
	{
		if (type.HasValue)
		{
			TerminalLineType valueOrDefault = type.GetValueOrDefault();
			terminal.m_command.AddOutput(valueOrDefault, line, wait);
		}
		else
		{
			terminal.m_command.AddOutput(line, spacing: false);
		}
	}

	public static void TerminalPrint(LG_ComputerTerminal terminal, string prefix, string text, bool spacing)
	{
		terminal.m_command.AddOutputWithPrefixAndTabbedIndentation(prefix, text, spacing);
	}

	public static void TerminalTyping(LG_ComputerTerminal terminal, string typed, bool sound)
	{
		if (sound)
		{
			terminal.SyncIncomingTerminalString(typed);
			return;
		}
		terminal.m_currentLine = typed;
		terminal.m_command.UpdateTerminalScreen(typed, hasLocalPlayer: false);
	}

	public static void TerminalScreen(LG_ComputerTerminal terminal, System.Collections.Generic.IReadOnlyList<string> lines, string typed)
	{
		LG_ComputerTerminalCommandInterpreter command = terminal.m_command;
		command.ClearOutputQueueAndScreenBuffer();
		Il2CppSystem.Collections.Generic.List<string> screenBuffer = command.m_screenBuffer;
		foreach (string line in lines)
		{
			Il2CppSystem.Collections.Generic.List<LG_ComputerTerminalCommandInterpreter.TerminalLine> linebreakedLines = command.GetLinebreakedLines(line);
			for (int i = 0; i < linebreakedLines.Count; i++)
			{
				screenBuffer.Add(linebreakedLines[i].Text);
			}
		}
		int maxLines = command.m_maxLines;
		if (maxLines > 0 && screenBuffer.Count > maxLines)
		{
			screenBuffer.RemoveRange(0, screenBuffer.Count - maxLines);
		}
		terminal.m_currentLine = typed;
		command.UpdateTerminalScreen(typed, hasLocalPlayer: false);
	}

	public static void TerminalLines(LG_ComputerTerminal terminal, System.Collections.Generic.List<string> into)
	{
		Il2CppSystem.Collections.Generic.List<string> screenBuffer = terminal.m_command.m_screenBuffer;
		for (int i = 0; i < screenBuffer.Count; i++)
		{
			into.Add(screenBuffer[i]);
		}
	}

	public static bool Bulkhead(LG_BulkheadDoorController_Core core, byte status, bool instant)
	{
		if (core.m_stateReplicator == null)
		{
			return false;
		}
		pBulkheadDCState state = core.m_stateReplicator.State;
		pBulkheadDCState newState = state;
		newState.status = (eBulkheadDCStatus)status;
		core.OnStateChange(state, newState, instant);
		return true;
	}

	public static bool BulkheadStatus(LG_BulkheadDoorController_Core core, out byte status)
	{
		status = 0;
		if (core.m_stateReplicator == null)
		{
			return false;
		}
		status = (byte)core.m_stateReplicator.State.status;
		return true;
	}

	public static bool Hsu(LG_HSUActivator_Core core, byte status, bool sequenceIncomplete, bool instant)
	{
		if (core.m_stateReplicator == null)
		{
			return false;
		}
		pHSUActivatorState state = core.m_stateReplicator.State;
		pHSUActivatorState newState = state;
		newState.status = (eHSUActivatorStatus)status;
		newState.isSequenceIncomplete = sequenceIncomplete;
		core.OnStateChange(state, newState, instant);
		return true;
	}

	public static bool HsuStatus(LG_HSUActivator_Core core, out byte status, out bool sequenceIncomplete)
	{
		status = 0;
		sequenceIncomplete = false;
		if (core.m_stateReplicator == null)
		{
			return false;
		}
		pHSUActivatorState state = core.m_stateReplicator.State;
		status = (byte)state.status;
		sequenceIncomplete = state.isSequenceIncomplete;
		return true;
	}

	public static bool Portal(LG_DimensionPortal portal, byte status, bool closed, bool sequenceIncomplete, bool instant)
	{
		if (portal.m_stateReplicator == null)
		{
			return false;
		}
		pDimensionPortalState state = portal.m_stateReplicator.State;
		pDimensionPortalState newState = state;
		newState.status = (eDimensionPortalStatus)status;
		newState.isClosed = closed;
		newState.isSequenceIncomplete = sequenceIncomplete;
		portal.OnStateChange(state, newState, instant);
		return true;
	}

	public static bool PortalStatus(LG_DimensionPortal portal, out byte status, out bool closed, out bool sequenceIncomplete)
	{
		status = 0;
		closed = (sequenceIncomplete = false);
		if (portal.m_stateReplicator == null)
		{
			return false;
		}
		pDimensionPortalState state = portal.m_stateReplicator.State;
		status = (byte)state.status;
		closed = state.isClosed;
		sequenceIncomplete = state.isSequenceIncomplete;
		return true;
	}

	public static bool GeneratorCluster(LG_PowerGeneratorCluster cluster, int fogStep, bool instant)
	{
		if (cluster.m_stateReplicator == null)
		{
			return false;
		}
		pPowerGeneratorClusterState state = cluster.m_stateReplicator.State;
		pPowerGeneratorClusterState newState = state;
		newState.currentFogStepIndex = fogStep;
		cluster.OnStateChange(state, newState, instant);
		return true;
	}

	public static bool GeneratorClusterStep(LG_PowerGeneratorCluster cluster, out int fogStep)
	{
		fogStep = 0;
		if (cluster.m_stateReplicator == null)
		{
			return false;
		}
		fogStep = cluster.m_stateReplicator.State.currentFogStepIndex;
		return true;
	}

	public static bool FogTurbine(HeavyFogRepellerGlobalState turbine, byte status, byte owner, Vector3 at, bool instant)
	{
		if (turbine.m_stateReplicator == null)
		{
			return false;
		}
		pCarryItemWithGlobalState_State state = turbine.m_stateReplicator.State;
		pCarryItemWithGlobalState_State newState = state;
		newState.status = status;
		newState.owner = (eCarryItemWithGlobalStateOwner)owner;
		newState.staticPosition = at;
		turbine.OnStateChange(state, newState, instant);
		return true;
	}

	public static bool FogTurbineState(HeavyFogRepellerGlobalState turbine, out byte status, out byte owner, out Vector3 at)
	{
		status = (owner = 0);
		at = default(Vector3);
		if (turbine.m_stateReplicator == null)
		{
			return false;
		}
		pCarryItemWithGlobalState_State state = turbine.m_stateReplicator.State;
		status = state.status;
		owner = (byte)state.owner;
		at = state.staticPosition;
		return true;
	}

	public static bool ScanMove(CP_BasicMovable movable, float lerp, bool paused, bool instant)
	{
		if (movable.m_stateReplicator == null)
		{
			return false;
		}
		pMovableStateSync state = movable.m_stateReplicator.State;
		pMovableStateSync newState = state;
		newState.lerp = lerp;
		newState.paused = paused;
		movable.OnStateChange(state, newState, instant);
		return true;
	}

	public static bool ScanMoveState(CP_BasicMovable movable, out float lerp, out bool paused)
	{
		lerp = 0f;
		paused = false;
		if (movable.m_stateReplicator == null)
		{
			return false;
		}
		pMovableStateSync state = movable.m_stateReplicator.State;
		lerp = state.lerp;
		paused = state.paused;
		return true;
	}

	public static void HolopathReveal(CP_Holopath_Spline spline, bool instant)
	{
		if (!instant)
		{
			spline.Reveal();
			return;
		}
		spline.SetVisible(vis: true);
		spline.SetSplineProgress(1f);
	}

	public static void Spitter(InfectionSpitter spitter, bool glued)
	{
		if (glued)
		{
			if (!spitter.m_isGlued)
			{
				spitter.DoGetGlued();
			}
		}
		else if (!spitter.m_isExploding)
		{
			spitter.DoExplode();
		}
	}

	private static pDoorState DoorState(eDoorStatus status, bool instant)
	{
		bool flag = (((uint)((int)status - 10) <= (uint)eDoorStatus.Closed || status == eDoorStatus.Opening) ? true : false);
		bool flag2 = flag;
		float animProgress = ((flag2 && (instant || status == eDoorStatus.Destroyed)) ? 1f : 0f);
		pDoorState result = default(pDoorState);
		result.status = status;
		result.animProgress = animProgress;
		result.hasBeenOpenedDuringGame = flag2;
		return result;
	}
}
