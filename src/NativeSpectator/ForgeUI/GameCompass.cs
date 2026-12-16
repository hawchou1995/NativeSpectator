using System;
using ForgeCore;
using Player;
using SNetwork;
using UnityEngine;

namespace ForgeUI;

public sealed class GameCompass
{
	private const int Slots = 4;

	private const int ModPoints = 32;

	private const int Capacity = 38;

	private const float LookupEvery = 1f;

	private readonly CompassReading _reading = new CompassReading(38);

	private SNet_StateReplicator<pNavMarkerState, pNavMarkerInteraction>? _locator;

	private SNet_StateReplicator<pNavMarkerState, pNavMarkerInteraction>? _terminal;

	private readonly PlayerAgent?[] _mates = new PlayerAgent[4];

	private readonly int[] _mateSlot = new int[4];

	private readonly Color[] _mateColour = new Color[4];

	private int _mateCount;

	private Transform? _eye;

	private int _frame = -1;

	private float _lookupAt = float.NegativeInfinity;

	private bool _failing;

	public int Count
	{
		get
		{
			Read();
			return _reading.Count;
		}
	}

	internal GameCompass()
	{
	}

	public CompassPoint Get(int index)
	{
		Read();
		return _reading.Get(index);
	}

	private void Read()
	{
		if (_frame == Frame.Count)
		{
			return;
		}
		_frame = Frame.Count;
		_reading.Begin();
		try
		{
			float unscaledTime = Frame.UnscaledTime;
			if (unscaledTime >= _lookupAt || _eye == null || _eye.WasCollected)
			{
				_lookupAt = unscaledTime + 1f;
				Lookup();
			}
			if (_eye == null || _eye.WasCollected)
			{
				return;
			}
			Beacon(_locator, CompassPointKind.Locator);
			Beacon(_terminal, CompassPointKind.TerminalPing);
			for (int i = 0; i < _mateCount; i++)
			{
				PlayerAgent playerAgent = _mates[i];
				if (!(playerAgent == null) && !playerAgent.WasCollected)
				{
					Vector3 position = playerAgent.Position;
					Color color = _mateColour[i];
					_reading.Add(position.x, position.y, position.z, CompassPointKind.Teammate, _mateSlot[i], playerColour: true, color.r, color.g, color.b);
				}
			}
			HudWaypoints.AddToCompass(_reading);
			Vector3 position2 = _eye.position;
			Vector3 forward = _eye.forward;
			_reading.Locate(position2.x, position2.y, position2.z, forward.x, forward.z);
			_failing = false;
		}
		catch (Exception ex)
		{
			_reading.Begin();
			if (!_failing)
			{
				Plugin.Error("ui-reading-games-compass-points-failed", "Reading the game's compass points failed (no points until it reads again): " + ex);
			}
			_failing = true;
		}
	}

	private void Beacon(SNet_StateReplicator<pNavMarkerState, pNavMarkerInteraction>? beacon, CompassPointKind kind)
	{
		if (beacon != null && !beacon.WasCollected)
		{
			pNavMarkerState state = beacon.State;
			if (state.status == eNavMarkerStatus.Visible)
			{
				Vector3 worldPos = state.worldPos;
				_reading.Add(worldPos.x, worldPos.y, worldPos.z, kind, -1, playerColour: false, 1f, 1f, 1f);
			}
		}
	}

	private void Lookup()
	{
		_mateCount = 0;
		_locator = (_terminal = null);
		Camera camera = HudScreen.WorldCamera();
		_eye = ((camera != null) ? camera.transform : null);
		GuiManager current = GuiManager.Current;
		if (current != null && !current.WasCollected)
		{
			_locator = Replicator(current.m_locatorBeacon);
			_terminal = Replicator(current.m_terminalPing);
		}
		Players.Each(this, delegate(GameCompass self, PlayerInfo info)
		{
			self.AddMate(info);
		});
		for (int i = _mateCount; i < 4; i++)
		{
			_mates[i] = null;
		}
	}

	private void AddMate(PlayerInfo info)
	{
		if (_mateCount < 4 && !info.IsLocal)
		{
			SNet_Player owner = info.Agent.Owner;
			_mates[_mateCount] = info.Agent;
			_mateSlot[_mateCount] = info.Slot;
			_mateColour[_mateCount] = ((owner != null) ? owner.PlayerColor : Color.white);
			_mateCount++;
		}
	}

	private static SNet_StateReplicator<pNavMarkerState, pNavMarkerInteraction>? Replicator(SyncedNavMarkerWrapper? wrapper)
	{
		if (!(wrapper == null) && !wrapper.WasCollected)
		{
			return wrapper.m_stateReplicator;
		}
		return null;
	}
}
