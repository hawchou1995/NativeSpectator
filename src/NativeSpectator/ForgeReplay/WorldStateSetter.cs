using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AIGraph;
using ChainedPuzzles;
using HawReplayFoundation;
using GameData;
using Il2CppSystem.Collections.Generic;
using LevelGeneration;
using Player;
using UnityEngine;

namespace ForgeReplay;

internal sealed class WorldStateSetter
{
	private enum SpawnOutcome : byte
	{
		Done,
		Retry,
		Failed
	}

	private const float Reach = 3f;

	private const float PlaceTolerance = 0.3f;

	private const int PickupModeIsTheRecordedOne = 1;

	private LG_SecurityDoor[]? _security;

	private LG_WeakDoor[]? _weak;

	private LG_PowerGenerator_Core[]? _generators;

	private System.Collections.Generic.List<LG_PickupItem_Sync>? _items;

	private ChainedPuzzleInstance[]? _puzzles;

	private CP_Bioscan_Core[]? _scans;

	private LG_ResourceContainer_Sync[]? _containers;

	private LG_WardenObjective_Reactor[]? _reactors;

	private LG_WeakLock[]? _locks;

	private CP_Cluster_Core[]? _clusters;

	private LG_DisinfectionStation[]? _stations;

	private readonly System.Collections.Generic.Dictionary<IntPtr, eDisinfectionStationStatus> _stationStatus = new System.Collections.Generic.Dictionary<IntPtr, eDisinfectionStationStatus>();

	private readonly System.Collections.Generic.Dictionary<ulong, LG_PickupItem_Sync> _itemByKey = new System.Collections.Generic.Dictionary<ulong, LG_PickupItem_Sync>();

	private readonly System.Collections.Generic.HashSet<IntPtr> _matched = new System.Collections.Generic.HashSet<IntPtr>();

	private readonly System.Collections.Generic.List<GameObject?> _spawned = new System.Collections.Generic.List<GameObject>();

	private readonly System.Collections.Generic.List<bool> _tried = new System.Collections.Generic.List<bool>();

	private readonly System.Collections.Generic.List<bool> _visible = new System.Collections.Generic.List<bool>();

	private readonly System.Collections.Generic.List<ulong> _spawnKey = new System.Collections.Generic.List<ulong>();

	private readonly System.Collections.Generic.HashSet<ulong> _later = new System.Collections.Generic.HashSet<ulong>();

	private readonly System.Collections.Generic.Dictionary<ulong, Vector3> _home = new System.Collections.Generic.Dictionary<ulong, Vector3>();

	private readonly System.Collections.Generic.Dictionary<IntPtr, (Component Door, GameObject Body, eDoorStatus Status)> _asleep = new System.Collections.Generic.Dictionary<IntPtr, (Component, GameObject, eDoorStatus)>();

	private static readonly System.Collections.Generic.List<IntPtr> Woken = new System.Collections.Generic.List<IntPtr>();

	private const float RequerySeconds = 5f;

	private float _requeryAt;

	private LG_BulkheadDoorController_Core[]? _bulkheads;

	private LG_HSUActivator_Core[]? _hsus;

	private LG_DimensionPortal[]? _portals;

	private LG_PowerGeneratorCluster[]? _generatorClusters;

	private HeavyFogRepellerGlobalState[]? _turbines;

	private CP_BasicMovable[]? _movables;

	private static bool _musicHeld;

	private static MUS_State _music;

	private static float _musicCheckAt;

	private const float MusicCheckSeconds = 1f;

	private bool _censusReread;

	private readonly System.Collections.Generic.Dictionary<(ushort Kind, ulong Key), Component> _kept = new System.Collections.Generic.Dictionary<(ushort, ulong), Component>();

	internal int Done { get; private set; }

	internal int Refused { get; private set; }

	internal static bool RestoringSecurityDoor { get; private set; }

	internal bool NotSpawnedYet(ulong key)
	{
		return _later.Contains(key);
	}

	internal void Home(ulong key, Vector3 at)
	{
		_home[key] = at;
	}

	internal Vector3? Home(ulong key)
	{
		if (!_home.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	internal LG_PickupItem_Sync? Known(ulong key)
	{
		if (!_itemByKey.TryGetValue(key, out LG_PickupItem_Sync value) || !(value != null) || value.WasCollected)
		{
			return null;
		}
		return value;
	}

	private void PutDoor(Component door, eDoorStatus status, bool instant)
	{
		GameObject gameObject = door.gameObject;
		if (!gameObject.activeInHierarchy)
		{
			_asleep[door.Pointer] = (door, gameObject, status);
			return;
		}
		_asleep.Remove(door.Pointer);
		if (door is LG_SecurityDoor door2)
		{
			bool restoringSecurityDoor = RestoringSecurityDoor;
			RestoringSecurityDoor = restoringSecurityDoor || Replayer.Active;
			try
			{
				WorldStates.Door(door2, status, instant);
				return;
			}
			finally
			{
				RestoringSecurityDoor = restoringSecurityDoor;
			}
		}
		if (door is LG_WeakDoor door3)
		{
			WorldStates.Door(door3, status, instant);
		}
	}

	internal void WakeDoors()
	{
		if (_asleep.Count == 0)
		{
			return;
		}
		Woken.Clear();
		foreach (var (item, tuple2) in _asleep)
		{
			if (tuple2.Item1 == null || tuple2.Item1.WasCollected || tuple2.Item2 == null || tuple2.Item2.activeInHierarchy)
			{
				Woken.Add(item);
			}
		}
		foreach (IntPtr item2 in Woken)
		{
			var (component, _, status) = _asleep[item2];
			_asleep.Remove(item2);
			if (component != null && !component.WasCollected)
			{
				PutDoor(component, status, instant: true);
			}
		}
	}

	internal void Reset()
	{
		_asleep.Clear();
		ForgetLists();
		_stationStatus.Clear();
		_requeryAt = 0f;
		_itemByKey.Clear();
		_home.Clear();
		_kept.Clear();
		_matched.Clear();
		_spawned.Clear();
		_tried.Clear();
		_visible.Clear();
		_spawnKey.Clear();
		_later.Clear();
		int done = (Refused = 0);
		Done = done;
		_censusReread = false;
		if (_musicHeld && DramaManager.Current != null)
		{
			DramaManager.Current.enabled = true;
		}
		if (_musicHeld && MusicManager.Current != null)
		{
			MusicManager.Current.enabled = true;
		}
		_musicHeld = false;
	}

	private void ForgetLists()
	{
		_bulkheads = null;
		_hsus = null;
		_portals = null;
		_generatorClusters = null;
		_turbines = null;
		_movables = null;
		_security = null;
		_weak = null;
		_generators = null;
		_items = null;
		_puzzles = null;
		_scans = null;
		_containers = null;
		_reactors = null;
		_locks = null;
		_clusters = null;
		_stations = null;
	}

	public bool Set(ushort kind, ulong key, Vector3 near, ulong state, ulong extra, bool instant)
	{
		bool flag = Apply(kind, key, near, state, extra, instant);
		if (!flag && Time.unscaledTime >= _requeryAt)
		{
			_requeryAt = Time.unscaledTime + 5f;
			ForgetLists();
			flag = Apply(kind, key, near, state, extra, instant);
		}
		if (flag)
		{
			Done++;
		}
		else
		{
			Refused++;
		}
		return flag;
	}

	private bool Apply(ushort kind, ulong key, Vector3 near, ulong state, ulong extra, bool instant)
	{
		switch (kind)
		{
		case 20:
		{
			Component component = Kept(kind, key);
			if ((component is LG_SecurityDoor || component is LG_WeakDoor) ? true : false)
			{
				PutDoor(component, (eDoorStatus)state, instant);
				return true;
			}
			if (_security == null)
			{
				_security = UnityEngine.Object.FindObjectsOfType<LG_SecurityDoor>();
			}
			if (_weak == null)
			{
				_weak = UnityEngine.Object.FindObjectsOfType<LG_WeakDoor>();
			}
			float distance;
			LG_SecurityDoor lG_SecurityDoor = Nearest(_security, near, out distance);
			float distance2;
			LG_WeakDoor lG_WeakDoor = Nearest(_weak, near, out distance2);
			if (lG_SecurityDoor != null && (lG_WeakDoor == null || distance <= distance2))
			{
				_kept[(kind, key)] = lG_SecurityDoor;
				PutDoor(lG_SecurityDoor, (eDoorStatus)state, instant);
				return true;
			}
			if (lG_WeakDoor != null)
			{
				_kept[(kind, key)] = lG_WeakDoor;
				PutDoor(lG_WeakDoor, (eDoorStatus)state, instant);
				return true;
			}
			return false;
		}
		case 25:
		{
			if (_generators == null)
			{
				_generators = UnityEngine.Object.FindObjectsOfType<LG_PowerGenerator_Core>();
			}
			LG_PowerGenerator_Core lG_PowerGenerator_Core = Found(kind, key, _generators, near);
			if (lG_PowerGenerator_Core == null)
			{
				return false;
			}
			WorldStates.Generator(lG_PowerGenerator_Core, (ePowerGeneratorStatus)state, instant);
			return true;
		}
		case 27:
		{
			LG_PickupItem_Sync lG_PickupItem_Sync = Item(key, near);
			if (lG_PickupItem_Sync == null)
			{
				return false;
			}
			ePickupItemStatus ePickupItemStatus = (ePickupItemStatus)state;
			bool flag = ePickupItemStatus == ePickupItemStatus.PlacedInLevel && Vector3.Distance(lG_PickupItem_Sync.transform.position, near) > 0.3f;
			WorldStates.Item(lG_PickupItem_Sync, ePickupItemStatus, instant, flag ? new Vector3?(near) : null);
			return true;
		}
		case 22:
		{
			if (_puzzles == null)
			{
				_puzzles = UnityEngine.Object.FindObjectsOfType<ChainedPuzzleInstance>();
			}
			ChainedPuzzleInstance chainedPuzzleInstance = Found(kind, key, _puzzles, near);
			if (chainedPuzzleInstance == null)
			{
				return false;
			}
			WorldStates.Puzzle(chainedPuzzleInstance, (eChainedPuzzleStatus)state, instant);
			return true;
		}
		case 21:
		{
			if (_scans == null)
			{
				_scans = UnityEngine.Object.FindObjectsOfType<CP_Bioscan_Core>();
			}
			CP_Bioscan_Core cP_Bioscan_Core = Found(kind, key, _scans, near);
			if (cP_Bioscan_Core == null)
			{
				return false;
			}
			Il2CppSystem.Collections.Generic.List<PlayerAgent> list = new Il2CppSystem.Collections.Generic.List<PlayerAgent>();
			for (int i = 0; i < 4; i++)
			{
				if (((extra >> 8 + i) & 1) != 0L)
				{
					PlayerAgent local = Players.Local;
					if (local != null)
					{
						list.Add(local);
					}
				}
			}
			WorldStates.Scan(cP_Bioscan_Core, (eBioscanStatus)state, (float)(extra & 0xFF) / 100f, list, (int)((extra >> 12) & 0xF), instant);
			return true;
		}
		case 42:
		{
			if (_containers == null)
			{
				_containers = UnityEngine.Object.FindObjectsOfType<LG_ResourceContainer_Sync>();
			}
			LG_ResourceContainer_Sync lG_ResourceContainer_Sync = Found(kind, key, _containers, near);
			if (lG_ResourceContainer_Sync == null)
			{
				return false;
			}
			WorldStates.Container(lG_ResourceContainer_Sync, (eResourceContainerStatus)state, instant);
			return true;
		}
		case 43:
		{
			if (_reactors == null)
			{
				_reactors = UnityEngine.Object.FindObjectsOfType<LG_WardenObjective_Reactor>();
			}
			LG_WardenObjective_Reactor lG_WardenObjective_Reactor = Found(kind, key, _reactors, near);
			if (lG_WardenObjective_Reactor == null)
			{
				return false;
			}
			WorldStates.Reactor(lG_WardenObjective_Reactor, (eReactorStatus)state, (float)extra / 100f, instant);
			return true;
		}
		case 60:
			SetMusic((MUS_State)state);
			return true;
		case 76:
		{
			LG_WeakLock lG_WeakLock = Found(kind, key, _locks ?? (_locks = UnityEngine.Object.FindObjectsOfType<LG_WeakLock>()), near);
			if (lG_WeakLock == null)
			{
				return false;
			}
			WorldStates.WeakLock(lG_WeakLock, (eWeakLockStatus)state, (extra & 1) == 1, instant);
			return true;
		}
		case 82:
		{
			CP_Cluster_Core cP_Cluster_Core = Found(kind, key, _clusters ?? (_clusters = UnityEngine.Object.FindObjectsOfType<CP_Cluster_Core>()), near);
			if (cP_Cluster_Core == null)
			{
				return false;
			}
			return WorldStates.Cluster(cP_Cluster_Core, (eClusterStatus)state, (float)extra / 100f, instant);
		}
		case 59:
		{
			LG_DisinfectionStation lG_DisinfectionStation = Found(kind, key, _stations ?? (_stations = UnityEngine.Object.FindObjectsOfType<LG_DisinfectionStation>()), near);
			if (lG_DisinfectionStation == null)
			{
				return false;
			}
			eDisinfectionStationStatus eDisinfectionStationStatus = (eDisinfectionStationStatus)state;
			_stationStatus.TryGetValue(lG_DisinfectionStation.Pointer, out var value);
			WorldStates.Disinfection(lG_DisinfectionStation, value, eDisinfectionStationStatus);
			_stationStatus[lG_DisinfectionStation.Pointer] = eDisinfectionStationStatus;
			return true;
		}
		default:
			return Mechanism(kind, key, near, state, extra, instant);
		}
	}

	private bool Mechanism(ushort kind, ulong key, Vector3 near, ulong state, ulong extra, bool instant)
	{
		try
		{
			switch (kind)
			{
			case 77:
			{
				LG_BulkheadDoorController_Core lG_BulkheadDoorController_Core = Found(kind, key, _bulkheads ?? (_bulkheads = UnityEngine.Object.FindObjectsOfType<LG_BulkheadDoorController_Core>()), near);
				return (object)lG_BulkheadDoorController_Core != null && WorldStates.Bulkhead(lG_BulkheadDoorController_Core, (byte)state, instant);
			}
			case 78:
			{
				LG_HSUActivator_Core lG_HSUActivator_Core = Found(kind, key, _hsus ?? (_hsus = UnityEngine.Object.FindObjectsOfType<LG_HSUActivator_Core>()), near);
				return (object)lG_HSUActivator_Core != null && WorldStates.Hsu(lG_HSUActivator_Core, (byte)state, (extra & 1) == 1, instant);
			}
			case 79:
			{
				LG_DimensionPortal lG_DimensionPortal = Found(kind, key, _portals ?? (_portals = UnityEngine.Object.FindObjectsOfType<LG_DimensionPortal>()), near);
				return (object)lG_DimensionPortal != null && WorldStates.Portal(lG_DimensionPortal, (byte)state, (extra & 1) == 1, (extra & 2) == 2, instant);
			}
			case 80:
			{
				LG_PowerGeneratorCluster lG_PowerGeneratorCluster = Found(kind, key, _generatorClusters ?? (_generatorClusters = UnityEngine.Object.FindObjectsOfType<LG_PowerGeneratorCluster>()), near);
				return (object)lG_PowerGeneratorCluster != null && WorldStates.GeneratorCluster(lG_PowerGeneratorCluster, (int)state, instant);
			}
			case 81:
			{
				HeavyFogRepellerGlobalState heavyFogRepellerGlobalState = Found(kind, key, _turbines ?? (_turbines = LevelFind.All<HeavyFogRepellerGlobalState>()), near);
				if ((object)heavyFogRepellerGlobalState == null)
				{
					return false;
				}
				byte owner = (byte)(((byte)(extra & 0xFF) == 1) ? 2 : ((byte)(extra & 0xFF)));
				return WorldStates.FogTurbine(heavyFogRepellerGlobalState, (byte)state, owner, near, instant);
			}
			case 84:
			{
				CP_BasicMovable cP_BasicMovable = (Kept(21, key) as CP_Bioscan_Core)?.GetComponent<CP_BasicMovable>() ?? Found(kind, key, MovingScans(), near);
				return cP_BasicMovable != null && WorldStates.ScanMove(cP_BasicMovable, (float)state / 1000f, extra == 1, instant);
			}
			case 85:
			{
				InfectionSpitter infectionSpitter = SpitterAt(near);
				if (infectionSpitter == null)
				{
					return false;
				}
				if (state != 0L)
				{
					WorldStates.Spitter(infectionSpitter, state == 2);
				}
				return true;
			}
			default:
				return false;
			}
		}
		catch (Exception ex)
		{
			Skipped.Note("a level machine refused its recorded state", "kind " + kind + ": " + ex.Message);
			return false;
		}
	}

	private CP_BasicMovable[] MovingScans()
	{
		return _movables ?? (_movables = UnityEngine.Object.FindObjectsOfType<CP_BasicMovable>());
	}

	private static InfectionSpitter? SpitterAt(Vector3 near)
	{
		Il2CppSystem.Collections.Generic.List<InfectionSpitter> s_allSpitters = InfectionSpitter.s_allSpitters;
		if (s_allSpitters == null)
		{
			return null;
		}
		InfectionSpitter result = null;
		float num = 3f;
		for (int i = 0; i < s_allSpitters.Count; i++)
		{
			InfectionSpitter infectionSpitter = s_allSpitters[i];
			if (!(infectionSpitter == null) && !infectionSpitter.WasCollected)
			{
				float num2 = Vector3.Distance(infectionSpitter.m_position, near);
				if (num2 <= num)
				{
					result = infectionSpitter;
					num = num2;
				}
			}
		}
		return result;
	}

	public bool Original(ushort kind, Vector3 near, out ulong state, out ulong extra)
	{
		state = (extra = 0uL);
		switch (kind)
		{
		case 20:
		{
			if (_security == null)
			{
				_security = UnityEngine.Object.FindObjectsOfType<LG_SecurityDoor>();
			}
			if (_weak == null)
			{
				_weak = UnityEngine.Object.FindObjectsOfType<LG_WeakDoor>();
			}
			float distance2;
			LG_SecurityDoor lG_SecurityDoor = Nearest(_security, near, out distance2);
			float distance3;
			LG_WeakDoor lG_WeakDoor = Nearest(_weak, near, out distance3);
			if (lG_SecurityDoor != null && (lG_WeakDoor == null || distance2 <= distance3))
			{
				state = (ulong)(int)lG_SecurityDoor.LastStatus;
				return true;
			}
			if (lG_WeakDoor == null)
			{
				return false;
			}
			state = (ulong)(int)lG_WeakDoor.LastStatus;
			return true;
		}
		case 76:
		{
			float distance;
			LG_WeakLock lG_WeakLock = Nearest(_locks ?? (_locks = UnityEngine.Object.FindObjectsOfType<LG_WeakLock>()), near, out distance);
			if (lG_WeakLock == null)
			{
				return false;
			}
			state = (ulong)(int)lG_WeakLock.Status;
			return true;
		}
		default:
			return MechanismOriginal(kind, near, out state, out extra);
		}
	}

	private bool MechanismOriginal(ushort kind, Vector3 near, out ulong state, out ulong extra)
	{
		state = (extra = 0uL);
		float distance;
		switch (kind)
		{
		case 77:
		{
			LG_BulkheadDoorController_Core lG_BulkheadDoorController_Core = Nearest(_bulkheads ?? (_bulkheads = UnityEngine.Object.FindObjectsOfType<LG_BulkheadDoorController_Core>()), near, out distance);
			if ((object)lG_BulkheadDoorController_Core == null || !WorldStates.BulkheadStatus(lG_BulkheadDoorController_Core, out var status))
			{
				return false;
			}
			state = status;
			return true;
		}
		case 78:
		{
			LG_HSUActivator_Core lG_HSUActivator_Core = Nearest(_hsus ?? (_hsus = UnityEngine.Object.FindObjectsOfType<LG_HSUActivator_Core>()), near, out distance);
			if ((object)lG_HSUActivator_Core == null || !WorldStates.HsuStatus(lG_HSUActivator_Core, out var status2, out var sequenceIncomplete))
			{
				return false;
			}
			state = status2;
			extra = (ulong)(sequenceIncomplete ? 1 : 0);
			return true;
		}
		case 79:
		{
			LG_DimensionPortal lG_DimensionPortal = Nearest(_portals ?? (_portals = UnityEngine.Object.FindObjectsOfType<LG_DimensionPortal>()), near, out distance);
			if ((object)lG_DimensionPortal == null || !WorldStates.PortalStatus(lG_DimensionPortal, out var status3, out var closed, out var sequenceIncomplete2))
			{
				return false;
			}
			state = status3;
			extra = (ulong)(closed ? 1 : 0) | (ulong)(sequenceIncomplete2 ? 2 : 0);
			return true;
		}
		case 80:
		{
			LG_PowerGeneratorCluster lG_PowerGeneratorCluster = Nearest(_generatorClusters ?? (_generatorClusters = UnityEngine.Object.FindObjectsOfType<LG_PowerGeneratorCluster>()), near, out distance);
			if ((object)lG_PowerGeneratorCluster == null || !WorldStates.GeneratorClusterStep(lG_PowerGeneratorCluster, out var fogStep))
			{
				return false;
			}
			state = (ulong)Math.Max(0, fogStep);
			return true;
		}
		case 81:
		{
			HeavyFogRepellerGlobalState heavyFogRepellerGlobalState = Nearest(_turbines ?? (_turbines = LevelFind.All<HeavyFogRepellerGlobalState>()), near, out distance);
			if ((object)heavyFogRepellerGlobalState == null || !WorldStates.FogTurbineState(heavyFogRepellerGlobalState, out var status4, out var owner, out var _))
			{
				return false;
			}
			state = status4;
			extra = owner;
			return true;
		}
		case 84:
		{
			CP_BasicMovable cP_BasicMovable = Nearest(MovingScans(), near, out distance);
			if ((object)cP_BasicMovable == null || !WorldStates.ScanMoveState(cP_BasicMovable, out var lerp, out var paused))
			{
				return false;
			}
			state = (ulong)Math.Round(Mathf.Clamp01(lerp) * 1000f);
			extra = (ulong)(paused ? 1 : 0);
			return true;
		}
		default:
			return false;
		}
	}

	private static void SetMusic(MUS_State music)
	{
		_music = music;
		if (!_musicHeld && DramaManager.Current != null)
		{
			DramaManager.Current.enabled = false;
			if (MusicManager.Current != null)
			{
				MusicManager.Current.enabled = false;
			}
			_musicHeld = true;
		}
		MusicMachine machine = MusicManager.Machine;
		if (machine != null && machine.CurrentState != music)
		{
			machine.ChangeState(music);
		}
	}

	internal static void KeepMusic()
	{
		if (_musicHeld && !(Frame.UnscaledTime < _musicCheckAt))
		{
			_musicCheckAt = Frame.UnscaledTime + 1f;
			MusicMachine machine = MusicManager.Machine;
			if (machine != null && machine.CurrentState != _music)
			{
				machine.ChangeState(_music);
			}
		}
	}

	internal string Inspect(string kind)
	{
		StringBuilder stringBuilder = new StringBuilder();
		System.Collections.Generic.IEnumerable<Component> enumerable2;
		if (!(kind == "boxes"))
		{
			System.Collections.Generic.IEnumerable<Component> enumerable = _kept.Values.OfType<Component>();
			enumerable2 = enumerable;
		}
		else
		{
			enumerable2 = ((System.Collections.Generic.IEnumerable<LG_ResourceContainer_Sync>)(_containers ?? Array.Empty<LG_ResourceContainer_Sync>())).Select((Func<LG_ResourceContainer_Sync, Component>)((LG_ResourceContainer_Sync c) => c));
		}
		foreach (Component item in enumerable2)
		{
			if (item == null || item.WasCollected)
			{
				continue;
			}
			stringBuilder.Append(item.GetIl2CppType().Name).Append(' ').Append(item.name)
				.Append(" at ")
				.Append(item.transform.position)
				.Append(" active ")
				.Append(item.gameObject.activeInHierarchy);
			foreach (Animator componentsInChild in item.GetComponentsInChildren<Animator>(includeInactive: true))
			{
				stringBuilder.Append(" anim ").Append(componentsInChild.name).Append(componentsInChild.enabled ? " on " : " off ")
					.Append(componentsInChild.cullingMode)
					.Append(' ')
					.Append(componentsInChild.isActiveAndEnabled ? componentsInChild.GetCurrentAnimatorStateInfo(0).shortNameHash : 0);
			}
			stringBuilder.Append('\n');
		}
		return stringBuilder.ToString();
	}

	internal string InspectPickups()
	{
		int num = 0;
		foreach (GameObject item in _spawned)
		{
			if (item != null && !item.WasCollected)
			{
				num++;
			}
		}
		return "keyed " + _itemByKey.Count + ", spawned " + num + ", listed " + (_items?.Count ?? 0);
	}

	internal void NotRecorded(LG_PickupItem_Sync pickup)
	{
		_matched.Add(pickup.Pointer);
	}

	private System.Collections.Generic.List<LG_PickupItem_Sync> Pickups()
	{
		return _items ?? (_items = new System.Collections.Generic.List<LG_PickupItem_Sync>(LevelFind.All<LG_PickupItem_Sync>()));
	}

	private LG_PickupItem_Sync? Item(ulong key, Vector3 near)
	{
		if (_itemByKey.TryGetValue(key, out LG_PickupItem_Sync value) && value != null && !value.WasCollected)
		{
			return value;
		}
		if (_home.TryGetValue(key, out var value2))
		{
			near = value2;
		}
		LG_PickupItem_Sync lG_PickupItem_Sync = null;
		float num = 3f;
		foreach (LG_PickupItem_Sync item in Pickups())
		{
			if (!(item == null) && !item.WasCollected && !_matched.Contains(item.Pointer))
			{
				float num2 = Vector3.Distance(item.transform.position, near);
				if (num2 <= num)
				{
					lG_PickupItem_Sync = item;
					num = num2;
				}
			}
		}
		if (lG_PickupItem_Sync == null)
		{
			return null;
		}
		_itemByKey[key] = lG_PickupItem_Sync;
		_matched.Add(lG_PickupItem_Sync.Pointer);
		return lG_PickupItem_Sync;
	}

	internal LG_PickupItem_Sync? ItemNear(Vector3 at)
	{
		LG_PickupItem_Sync result = null;
		float num = 3f;
		foreach (LG_PickupItem_Sync item in Pickups())
		{
			if (!(item == null) && !item.WasCollected)
			{
				float num2 = Vector3.Distance(item.transform.position, at);
				if (num2 <= num)
				{
					result = item;
					num = num2;
				}
			}
		}
		return result;
	}

	public int Spawns(System.Collections.Generic.IReadOnlyList<ItemSpawned> spawns, int count)
	{
		int num = 0;
		_later.Clear();
		for (int i = 0; i < Math.Max(count, _spawned.Count); i++)
		{
			if (i >= _spawned.Count)
			{
				_spawned.Add(null);
				_tried.Add(item: false);
				_visible.Add(item: true);
				_spawnKey.Add(0uL);
			}
			if (i < count)
			{
				_spawnKey[i] = spawns[i].Key;
			}
			else if (_spawnKey[i] != 0L)
			{
				_later.Add(_spawnKey[i]);
			}
			if (i < count && !_tried[i])
			{
				if (spawns[i].AtOpen && Bind(spawns[i]))
				{
					_tried[i] = true;
					continue;
				}
				GameObject made;
				SpawnOutcome spawnOutcome = Spawn(spawns[i], out made);
				_tried[i] = spawnOutcome != SpawnOutcome.Retry;
				_spawned[i] = made;
				if (spawnOutcome == SpawnOutcome.Failed)
				{
					num++;
				}
			}
			GameObject gameObject = _spawned[i];
			if (!(gameObject == null) && !gameObject.WasCollected)
			{
				bool flag = i < count;
				if (_visible[i] != flag)
				{
					_visible[i] = flag;
					gameObject.SetActive(flag);
				}
			}
		}
		return num;
	}

	private SpawnOutcome Spawn(ItemSpawned spawn, out GameObject? made)
	{
		made = null;
		if (!spawn.IsGroundPickup)
		{
			return SpawnOutcome.Done;
		}
		ItemDataBlock block = GameDataBlockBase<ItemDataBlock>.GetBlock(spawn.ItemId);
		if (block == null)
		{
			return SpawnOutcome.Done;
		}
		Vector3 vector = new Vector3(spawn.X, spawn.Y, spawn.Z);
		if (!Level.CourseNodeAt(vector, 1f, out AIG_CourseNode node, out int _) || node == null)
		{
			string text = spawn.ItemId.ToString();
			Vector3 vector2 = vector;
			Skipped.Note("a spawned item has no course node at its recorded place", "item " + text + " at " + vector2.ToString());
			return SpawnOutcome.Failed;
		}
		ItemSpawnRefusal refusal;
		ItemReplicator itemReplicator = Items.Spawn(spawn.ItemId, block.inventorySlot, null, ItemMode.Pickup, vector, Vec.Identity, node, out refusal);
		bool flag;
		switch (refusal)
		{
		case ItemSpawnRefusal.ModeMissing:
			return SpawnOutcome.Done;
		case ItemSpawnRefusal.NotReady:
		case ItemSpawnRefusal.ResultUnavailable:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return SpawnOutcome.Retry;
		}
		Item item = itemReplicator?.Item;
		if (item == null)
		{
			Skipped.Note("a spawned item could not be spawned", "item " + spawn.ItemId + ": " + refusal);
			return SpawnOutcome.Failed;
		}
		made = item.gameObject;
		LG_PickupItem_Sync componentInChildren = item.GetComponentInChildren<LG_PickupItem_Sync>();
		if (componentInChildren != null)
		{
			Pickups().Add(componentInChildren);
			if (spawn.Key != 0L)
			{
				Keep(spawn.Key, componentInChildren);
			}
		}
		return SpawnOutcome.Done;
	}

	private void Keep(ulong key, LG_PickupItem_Sync pickup)
	{
		_itemByKey[key] = pickup;
		_matched.Add(pickup.Pointer);
	}

	private bool Bind(ItemSpawned spawn)
	{
		if (spawn.Key == 0L || Known(spawn.Key) != null)
		{
			return spawn.Key != 0;
		}
		Vector3 b = new Vector3(spawn.X, spawn.Y, spawn.Z);
		for (int i = 0; i < 2; i++)
		{
			LG_PickupItem_Sync lG_PickupItem_Sync = null;
			float num = 3f;
			foreach (LG_PickupItem_Sync item2 in Pickups())
			{
				if (item2 == null || item2.WasCollected || _matched.Contains(item2.Pointer))
				{
					continue;
				}
				float num2 = Vector3.Distance(item2.transform.position, b);
				if (!(num2 > num))
				{
					Item item = item2.item;
					if (!(item == null) && !item.WasCollected && item.pItemData.itemID_gearCRC == spawn.ItemId)
					{
						lG_PickupItem_Sync = item2;
						num = num2;
					}
				}
			}
			if (lG_PickupItem_Sync != null)
			{
				Keep(spawn.Key, lG_PickupItem_Sync);
				return true;
			}
			if (_censusReread)
			{
				return false;
			}
			_censusReread = true;
			_items = null;
		}
		return false;
	}

	private Component? Kept(ushort kind, ulong key)
	{
		if (!_kept.TryGetValue((kind, key), out Component value) || !(value != null) || value.WasCollected)
		{
			return null;
		}
		return value;
	}

	private T? Found<T>(ushort kind, ulong key, T[] all, Vector3 near) where T : Component
	{
		if (Kept(kind, key) is T result)
		{
			return result;
		}
		float distance;
		T val = Nearest(all, near, out distance);
		if (val != null)
		{
			_kept[(kind, key)] = val;
		}
		return val;
	}

	private static T? Nearest<T>(T[] all, Vector3 near, out float distance) where T : Component
	{
		T result = null;
		distance = 3f;
		foreach (T val in all)
		{
			if (!(val == null))
			{
				float num = Vector3.Distance(val.transform.position, near);
				if (num <= distance)
				{
					result = val;
					distance = num;
				}
			}
		}
		return result;
	}
}
