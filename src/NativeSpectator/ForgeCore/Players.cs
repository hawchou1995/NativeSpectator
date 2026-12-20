using System;
using Il2CppSystem.Collections.Generic;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeCore;

public static class Players
{
	private static readonly (IntPtr Agent, PlayerMotion Motion)[] Seen = new(IntPtr, PlayerMotion)[8];

	private static Action<PlayerAgent, PlayerMotion, PlayerMotion>? _motionChanged;

	private static bool _watching;

	private static Action<SessionPlayer>? _joined;

	private static Action<SessionPlayer>? _left;

	private static PlayerAgent? _local;

	private static int _localFrame = -1;

	public const float WarpTolerance = 0.5f;

	public static PlayerAgent? Local
	{
		get
		{
			int count = Frame.Count;
			if (count == _localFrame && _local != null && !NativeObjects.Gone(_local))
			{
				return _local;
			}
			PlayerAgent localPlayerAgent = PlayerManager.GetLocalPlayerAgent();
			_local = ((localPlayerAgent == null || localPlayerAgent.WasCollected) ? null : localPlayerAgent);
			_localFrame = count;
			return _local;
		}
	}

	public static PlayerAgent? LocalAlive
	{
		get
		{
			PlayerAgent local = Local;
			if (!(local != null) || !local.Alive)
			{
				return null;
			}
			return local;
		}
	}

	public static bool Readable => PlayerManager.PlayerAgentsInLevel != null;

	public static int Count => PlayerManager.PlayerAgentsInLevel?.Count ?? 0;

	public static event Action<SessionPlayer>? Joined
	{
		add
		{
			_joined = (Action<SessionPlayer>)Delegate.Combine(_joined, value);
		}
		remove
		{
			_joined = (Action<SessionPlayer>)Delegate.Remove(_joined, value);
		}
	}

	public static event Action<SessionPlayer>? Left
	{
		add
		{
			_left = (Action<SessionPlayer>)Delegate.Combine(_left, value);
		}
		remove
		{
			_left = (Action<SessionPlayer>)Delegate.Remove(_left, value);
		}
	}

	public static event Action<PlayerAgent, PlayerMotion, PlayerMotion>? MotionChanged
	{
		add
		{
			_motionChanged = (Action<PlayerAgent, PlayerMotion, PlayerMotion>)Delegate.Combine(_motionChanged, value);
			if (!_watching)
			{
				_watching = true;
				Frame.OnUpdate("HawChow.NativeSpectator.Core", Watch);
				GameEvents.LevelEnded += ForgetMotion;
			}
		}
		remove
		{
			_motionChanged = (Action<PlayerAgent, PlayerMotion, PlayerMotion>)Delegate.Remove(_motionChanged, value);
			if (_motionChanged == null)
			{
				ForgetMotion();
			}
		}
	}

	public static bool OtherHumanInLobby()
	{
		if (SNet.Core == null || !SNet.IsInLobby)
		{
			return false;
		}
		SNet_PlayerSlotManager slots = SNet.Slots;
		if (slots != null)
		{
			int length = slots.PlayerSlots.Length;
			for (int i = 0; i < length; i++)
			{
				SNet_Player playerInSlot = slots.GetPlayerInSlot(i);
				if ((object)playerInSlot != null && !playerInSlot.IsLocal && !playerInSlot.IsBot)
				{
					return true;
				}
			}
		}
		List<SNet_Player> lobbyPlayers = SNet.LobbyPlayers;
		if (lobbyPlayers == null)
		{
			return false;
		}
		int count = lobbyPlayers.Count;
		for (int j = 0; j < count; j++)
		{
			SNet_Player playerInSlot = lobbyPlayers[j];
			if ((object)playerInSlot != null && !playerInSlot.IsLocal && !playerInSlot.IsBot)
			{
				return true;
			}
		}
		return false;
	}

	public static Camera? WorldCamera()
	{
		CameraController currentCam = CameraManager.CurrentCam;
		Camera camera = ((currentCam == null || currentCam.WasCollected) ? null : currentCam.m_camera);
		if (!NativeObjects.Gone(camera) && camera.isActiveAndEnabled)
		{
			return camera;
		}
		FPSCamera fPSCamera = Local?.FPSCamera;
		camera = ((fPSCamera == null || fPSCamera.WasCollected) ? null : fPSCamera.m_camera);
		if (!NativeObjects.Gone(camera))
		{
			return camera;
		}
		camera = Camera.main;
		if (!NativeObjects.Gone(camera))
		{
			return camera;
		}
		return null;
	}

	public static void Each(Action<PlayerInfo> visit)
	{
		Agents(visit, delegate(Action<PlayerInfo> visit, PlayerAgent agent)
		{
			visit(Info(agent));
		});
	}

	public static void Each<TState>(TState state, Action<TState, PlayerInfo> visit)
	{
		Agents((state, visit), delegate((TState state, Action<TState, PlayerInfo> visit) pair, PlayerAgent agent)
		{
			pair.visit(pair.state, Info(agent));
		});
	}

	private static void Agents<TState>(TState state, Action<TState, PlayerAgent> visit)
	{
		List<PlayerAgent> playerAgentsInLevel = PlayerManager.PlayerAgentsInLevel;
		if (playerAgentsInLevel == null)
		{
			return;
		}
		for (int i = 0; i < playerAgentsInLevel.Count; i++)
		{
			PlayerAgent playerAgent = playerAgentsInLevel[i];
			if (!(playerAgent == null) && !playerAgent.WasCollected)
			{
				visit(state, playerAgent);
			}
		}
	}

	private static PlayerInfo Info(PlayerAgent agent)
	{
		SNet_Player owner = agent.Owner;
		return new PlayerInfo(agent, (owner == null) ? 0 : owner.Lookup, agent.PlayerSlotIndex, owner != null && owner.IsLocal, owner != null && owner.IsBot);
	}

	internal static void NoteSession(SessionPlayer player, bool added)
	{
		Log.For("ForgeCore").RaiseEach(added ? _joined : _left, player, "core-player-joined-left-handler-failed", added ? "player joined" : "player left");
	}

	public static PlayerMotion Motion(PlayerAgent agent)
	{
		PlayerLocomotion playerLocomotion = ((agent == null || agent.WasCollected) ? null : agent.Locomotion);
		if (!(playerLocomotion == null))
		{
			return (PlayerMotion)playerLocomotion.m_currentStateEnum;
		}
		return PlayerMotion.Empty;
	}

	public static void Face(PlayerAgent agent, Vector3 target)
	{
		if (!(agent == null) && !agent.WasCollected && agent.IsLocallyOwned && !(agent.FPSCamera == null))
		{
			Vector3 vector = target - agent.Position;
			vector.y = 0f;
			if (vector.sqrMagnitude > 0.0001f)
			{
				agent.FPSCamera.SetLookDirection(vector.normalized);
			}
		}
	}

	private static void ForgetMotion()
	{
		Array.Clear(Seen);
	}

	private static void Watch()
	{
		if (_motionChanged != null)
		{
			Agents(state: false, delegate(bool _, PlayerAgent agent)
			{
				Observe(agent, agent.PlayerSlotIndex);
			});
		}
	}

	private static void Observe(PlayerAgent agent, int slot)
	{
		if ((uint)slot >= (uint)Seen.Length)
		{
			return;
		}
		PlayerMotion playerMotion = Motion(agent);
		ref(IntPtr, PlayerMotion) reference = ref Seen[slot];
		if (reference.Item1 != agent.Pointer)
		{
			reference = (agent.Pointer, playerMotion);
			return;
		}
		PlayerMotion item = reference.Item2;
		if (item == playerMotion)
		{
			return;
		}
		reference.Item2 = playerMotion;
		try
		{
			_motionChanged?.Invoke(agent, item, playerMotion);
		}
		catch (Exception ex)
		{
			Log.For("ForgeCore").ErrorOnce("core-player-motion-handler-failed", "A player motion handler failed: " + ex);
		}
	}

	public static PlayerAgent? At(int index)
	{
		return PlayerManager.PlayerAgentsInLevel[index];
	}

	public static bool SimulatedHere(SNet_Player? player)
	{
		if (player != null)
		{
			if (!player.IsLocal)
			{
				if (Session.IsHost)
				{
					return player.IsBot;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public static WarpResult Warp(PlayerAgent? agent, eDimensionIndex dimension, Vector3 position, Vector3 forward, WarpMode mode)
	{
		bool flag = agent != null && !agent.WasCollected;
		bool alive = false;
		bool stateWarpable = false;
		bool flag2 = false;
		bool flag3 = false;
		bool sameDimension = false;
		if (flag)
		{
			try
			{
				alive = agent.Alive;
				flag2 = agent.IsLocallyOwned;
				flag3 = flag2 || SimulatedHere(agent.Owner);
				sameDimension = agent.DimensionIndex == dimension;
				PlayerLocomotion locomotion = agent.Locomotion;
				HashSet<PlayerLocomotion.PLOC_State> warpableStates = agent.m_warpableStates;
				stateWarpable = locomotion != null && warpableStates != null && warpableStates.Contains(locomotion.m_currentStateEnum);
			}
			catch (Exception error)
			{
				return Faulted(error);
			}
		}
		WarpRefusal warpRefusal = WarpGate.Check(mode, flag, Session.IsHost, flag2, flag3, alive, stateWarpable, sameDimension);
		if (warpRefusal != 0)
		{
			return new WarpResult(Accepted: false, Landed: false, float.NaN, warpRefusal);
		}
		try
		{
			if (mode == WarpMode.Synced)
			{
				agent.RequestWarpToSync(dimension, position, forward, PlayerAgent.WarpOptions.None);
			}
			else
			{
				agent.TeleportTo(position);
				FPSCamera fPSCamera = agent.FPSCamera;
				if (fPSCamera != null && !fPSCamera.WasCollected && forward != Vector3.zero)
				{
					fPSCamera.SetLookDirection(forward);
				}
			}
		}
		catch (Exception error2)
		{
			return Faulted(error2);
		}
		if (mode == WarpMode.Synced && !flag3)
		{
			return new WarpResult(Accepted: true, Landed: false, float.NaN, WarpRefusal.None);
		}
		try
		{
			if (agent.WasCollected)
			{
				return new WarpResult(Accepted: true, Landed: false, float.NaN, WarpRefusal.None);
			}
			Transform transform = agent.transform;
			float num = ((transform == null) ? float.NaN : Vector3.Distance(transform.position, position));
			return new WarpResult(Accepted: true, num <= 0.5f, float.IsFinite(num) ? num : float.NaN, WarpRefusal.None);
		}
		catch (Exception ex)
		{
			Log.For("ForgeCore").ErrorOnce("core-reading-players-position-after-warp-failed", "Reading a player's position after a warp failed: " + ex);
			return new WarpResult(Accepted: true, Landed: false, float.NaN, WarpRefusal.None);
		}
	}

	private static WarpResult Faulted(Exception error)
	{
		Log.For("ForgeCore").ErrorOnce("core-player-warp-failed", "A player warp failed: " + error);
		return new WarpResult(Accepted: false, Landed: false, float.NaN, WarpRefusal.Faulted);
	}
}
