using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AIGraph;
using GameData;
using Globals;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using LevelGeneration;
using Player;
using UnityEngine;
using UnityEngine.AI;

namespace ForgeCore;

public static class Level
{
	private static ulong _dimensions;

	private const int MaxDimensions = 64;

	private static bool _expeditionReported;

	private const float RouteSampleRadius = 2f;

	private const float MoveLineHeight = 1f;

	private const float LookHeight = 2f;

	private const int RouteBuffer = 64;

	private static NavMeshPath? _path;

	private static readonly Il2CppStructArray<Vector3> PathCorners = new Il2CppStructArray<Vector3>(64L);

	public const float NavAgentRadius = 0.5f;

	public const float SampleReach = 0.6f;

	private const float FloorProbe = 1f;

	private const float MaxStep = 1.2f;

	private const float CapsuleRadius = 0.3f;

	private const float CapsuleLow = 0.45f;

	private const float CapsuleHigh = 1.45f;

	private const float SightHeight = 1f;

	public static string? ActiveKey
	{
		get
		{
			try
			{
				return RundownManager.ActiveExpeditionUniqueKey;
			}
			catch (Exception error)
			{
				ReportExpedition(error);
				return null;
			}
		}
	}

	internal static void SetDimensions(ulong present)
	{
		_dimensions = present;
	}

	public static bool TryActiveExpedition(out uint rundownId, out int tier, out int index)
	{
		rundownId = 0u;
		tier = 0;
		index = 0;
		try
		{
			pActiveExpedition activeExpeditionData = RundownManager.GetActiveExpeditionData();
			rundownId = Global.RundownIdToLoad;
			tier = (int)activeExpeditionData.tier;
			index = activeExpeditionData.expeditionIndex;
			return true;
		}
		catch (Exception error)
		{
			ReportExpedition(error);
			rundownId = 0u;
			tier = 0;
			index = 0;
			return false;
		}
	}

	private static void ReportExpedition(Exception error)
	{
		if (!_expeditionReported)
		{
			_expeditionReported = true;
			Plugin.Logger.ErrorOnce("core-game-could-not-name-active-expedition", "The game could not name the active expedition: " + error);
		}
	}

	public static bool HasDimension(int dimension)
	{
		if (dimension >= 0 && dimension < 64)
		{
			return (_dimensions & (ulong)(1L << dimension)) != 0;
		}
		return false;
	}

	public static bool CourseNodeAt(Vector3 position, float sample, out AIG_CourseNode? node, out int dimension, int preferredDimension = -1)
	{
		if (HasDimension(preferredDimension) && Try(preferredDimension, position, sample, out node))
		{
			dimension = preferredDimension;
			return true;
		}
		int num = Math.Min(21, 64);
		for (int i = 0; i < num; i++)
		{
			if (i != preferredDimension && HasDimension(i) && Try(i, position, sample, out node))
			{
				dimension = i;
				return true;
			}
		}
		node = null;
		dimension = -1;
		return false;
	}

	public static bool CourseNodeIn(int dimension, Vector3 position, float sample, out AIG_CourseNode? node)
	{
		return Try(dimension, position, sample, out node);
	}

	public static bool FloorBelow(Vector3 from, float distance, out RaycastHit hit)
	{
		if (Physics.Raycast(from, Vec.Down, out hit, distance, LayerManager.MASK_WORLD, QueryTriggerInteraction.Ignore) && hit.collider != null)
		{
			return !hit.collider.isTrigger;
		}
		return false;
	}

	public static bool GroundRay(Vector3 from, float distance, int mask, out RaycastHit hit)
	{
		return Physics.Raycast(from, Vec.Down, out hit, distance, mask);
	}

	private static bool Try(int dimension, Vector3 position, float sample, out AIG_CourseNode? node)
	{
		if (AIG_CourseNode.TryGetCourseNode((eDimensionIndex)dimension, position, sample, out var node2) && node2 != null && !node2.WasCollected)
		{
			node = node2;
			return true;
		}
		node = null;
		return false;
	}

	public static GenerationFingerprint? Fingerprint()
	{
		GenerationFingerprint result = null;
		foreach (string item in FingerprintSteps(delegate(GenerationFingerprint? found)
		{
			result = found;
		}))
		{
			_ = item;
		}
		return result;
	}

	public static System.Collections.Generic.IEnumerable<string> FingerprintSteps(Action<GenerationFingerprint?> done)
	{
		LG_Floor currentFloor = Builder.CurrentFloor;
		if (currentFloor == null)
		{
			done(null);
			yield break;
		}
		System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<string>> lines = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.IReadOnlyList<string>>();
		System.Collections.Generic.List<string> list = new System.Collections.Generic.List<string>();
		System.Collections.Generic.List<string> list2 = new System.Collections.Generic.List<string>();
		Il2CppSystem.Collections.Generic.List<LG_Zone>.Enumerator enumerator = currentFloor.allZones.GetEnumerator();
		while (enumerator.MoveNext())
		{
			LG_Zone current = enumerator.Current;
			if (current == null)
			{
				continue;
			}
			int num = current.m_areas?.Count ?? 0;
			list.Add(string.Join("|", current.ID, (int)current.DimensionIndex, (int)current.LocalIndex, current.AliasName, num, Cm(current.CenterPosition)));
			for (int i = 0; i < num; i++)
			{
				LG_Area lG_Area = current.m_areas[i];
				if (!(lG_Area == null))
				{
					list2.Add(string.Join("|", current.ID, i, lG_Area.m_geoArea, (lG_Area.m_geomorph != null) ? lG_Area.m_geomorph.name : "", (int)lG_Area.m_size, lG_Area.m_gates?.Count ?? 0, lG_Area.m_enemySpawnPoints?.Count ?? 0, Cm(lG_Area.Position)));
				}
			}
		}
		lines["zones"] = Sorted(list);
		lines["areas"] = Sorted(list2);
		yield return "zones";
		System.Collections.Generic.List<string> security = Describe<LG_SecurityDoor>("security").ToList();
		yield return "security-doors";
		System.Collections.Generic.List<string> weak = Describe<LG_WeakDoor>("weak").ToList();
		yield return "weak-doors";
		lines["doors"] = Sorted(security.Concat(weak));
		lines["terminals"] = Sorted(Describe<LG_ComputerTerminal>("terminal").ToList());
		yield return "terminals";
		lines["containers"] = Sorted(Describe<LG_ResourceContainer_Storage>("container").ToList());
		yield return "containers";
		lines["generators"] = Sorted(Describe<LG_PowerGenerator_Core>("generator").ToList());
		yield return "generators";
		lines["items"] = Sorted(Describe<ItemInLevel>("item").ToList());
		yield return "items";
		ulong num2 = Builder.CombinedCheckSum?.Checksum ?? 0;
		uint num3 = 0u;
		try
		{
			num3 = Builder.LevelGenExpedition?.GetChecksum() ?? 0;
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-reading-expedition-checksum-failed-counts-as", "Reading the expedition checksum failed; it counts as zero in the level fingerprint: " + ex);
		}
		System.Collections.Generic.Dictionary<string, string> dictionary = new System.Collections.Generic.Dictionary<string, string> { ["native"] = new Fingerprint().Add("combined", num2).Add("expedition", num3).Hex() };
		foreach (System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.IReadOnlyList<string>> item in lines)
		{
			item.Deconstruct(out var key, out var value);
			string text = key;
			System.Collections.Generic.IReadOnlyList<string> readOnlyList = value;
			Fingerprint fingerprint = new Fingerprint();
			foreach (string item2 in readOnlyList)
			{
				fingerprint.Add(text, item2);
			}
			dictionary[text] = fingerprint.Hex();
		}
		Fingerprint fingerprint2 = new Fingerprint();
		foreach (string item3 in dictionary.Keys.OrderBy<string, string>((string k) => k, StringComparer.Ordinal))
		{
			fingerprint2.Add(item3, dictionary[item3]);
		}
		done(new GenerationFingerprint
		{
			Whole = fingerprint2.Hex(),
			Sections = dictionary,
			Lines = lines,
			NativeChecksum = num2,
			ExpeditionChecksum = num3
		});
	}

	private static System.Collections.Generic.IReadOnlyList<string> Sorted(System.Collections.Generic.IEnumerable<string> lines)
	{
		System.Collections.Generic.List<string> list = lines.ToList();
		list.Sort(StringComparer.Ordinal);
		return list;
	}

	private static string Cm(Vector3 v)
	{
		return Math.Round(v.x * 100f).ToString(CultureInfo.InvariantCulture) + "," + Math.Round(v.y * 100f).ToString(CultureInfo.InvariantCulture) + "," + Math.Round(v.z * 100f).ToString(CultureInfo.InvariantCulture);
	}

	private static System.Collections.Generic.IEnumerable<string> Describe<T>(string label) where T : Component
	{
		Il2CppArrayBase<T> found = UnityEngine.Object.FindObjectsOfType<T>();
		for (int i = 0; i < found.Length; i++)
		{
			T val = found[i];
			if (!(val == null))
			{
				yield return label + "|" + val.gameObject.name + "|" + Cm(val.transform.position);
			}
		}
	}

	public static bool TrySnap(Vector3 position, float reach, out Vector3 snapped)
	{
		NavMeshHit hit;
		bool flag = NavMesh.SamplePosition(position, out hit, reach, -1);
		snapped = (flag ? hit.position : position);
		return flag;
	}

	public static bool TryFreeRadius(Vector3 floorPoint, out float radius)
	{
		NavMeshHit hit;
		bool flag = NavMesh.FindClosestEdge(floorPoint, out hit, -1);
		radius = (flag ? (hit.distance + 0.5f) : 0f);
		return flag;
	}

	public static bool TryRoute(Vector3 from, Vector3 to, float maxLength, Span<Vector3> corners, out int count)
	{
		count = 0;
		if (!TrySnap(from, 2f, out var snapped) || !TrySnap(to, 2f, out var snapped2))
		{
			return false;
		}
		if (_path == null)
		{
			_path = new NavMeshPath();
		}
		if (!NavMesh.CalculatePath(snapped, snapped2, -1, _path) || _path.status != 0)
		{
			return false;
		}
		int cornersNonAlloc = _path.GetCornersNonAlloc(PathCorners);
		if (cornersNonAlloc >= PathCorners.Length)
		{
			return false;
		}
		float num = 0f;
		for (int i = 1; i < cornersNonAlloc; i++)
		{
			num += Vec.Length(PathCorners[i] - PathCorners[i - 1]);
			if (num > maxLength || i > corners.Length)
			{
				return false;
			}
			corners[i - 1] = PathCorners[i];
		}
		count = Math.Max(0, cornersNonAlloc - 1);
		return true;
	}

	public static float LiftUnderRoof(Vector3 point, float lift, float min)
	{
		if (!Physics.Raycast(point + Vec.Up * 0.1f, Vec.Up, out var hitInfo, lift, LayerManager.MASK_WORLD, QueryTriggerInteraction.Ignore))
		{
			return lift;
		}
		return Mathf.Max(min, hitInfo.point.y - point.y - 0.15f);
	}

	public static bool HasSight(Vector3 floorPoint, Vector3 aim)
	{
		float num = LiftUnderRoof(floorPoint, 2f, 0.2f);
		return !Physics.Linecast(floorPoint + Vec.Up * num, aim, LayerManager.MASK_WORLD, QueryTriggerInteraction.Ignore);
	}

	public static bool Blocked(Vector3 from, Vector3 to)
	{
		return Physics.Linecast(from + Vec.Up * 1f, to + Vec.Up * 1f, LayerManager.MASK_WORLD, QueryTriggerInteraction.Ignore);
	}

	public static PlayerAgent? PlayerByLookup(ulong lookup)
	{
		int index;
		return PlayerByLookup(lookup, out index);
	}

	public static PlayerAgent? PlayerByLookup(ulong lookup, out int index)
	{
		Il2CppSystem.Collections.Generic.List<PlayerAgent> playerAgentsInLevel = PlayerManager.PlayerAgentsInLevel;
		index = ((playerAgentsInLevel == null) ? (-1) : RosterSearch.IndexOf(playerAgentsInLevel.Count, playerAgentsInLevel, (Il2CppSystem.Collections.Generic.List<PlayerAgent> list, int i) => LookupOf(list[i]), lookup));
		if (index >= 0)
		{
			return playerAgentsInLevel[index];
		}
		return null;
	}

	public static bool IsPlayer(PlayerAgent? agent, ulong lookup)
	{
		if (lookup != 0L)
		{
			return LookupOf(agent) == lookup;
		}
		return false;
	}

	private static ulong LookupOf(PlayerAgent? agent)
	{
		if (!(agent == null) && !agent.WasCollected && !(agent.Owner == null))
		{
			return agent.Owner.Lookup;
		}
		return 0uL;
	}

	public static bool TryCurrentLevel(out LevelId id, out LevelSeeds seeds)
	{
		id = default(LevelId);
		seeds = default(LevelSeeds);
		try
		{
			if (!TryActiveExpedition(out var rundownId, out var tier, out var index))
			{
				return false;
			}
			ExpeditionInTierData activeExpedition = RundownManager.ActiveExpedition;
			if (activeExpedition == null)
			{
				return false;
			}
			SeedRandom hostIDSeedRandom = Builder.HostIDSeedRandom;
			SeedRandom sessionSeedRandom = Builder.SessionSeedRandom;
			if (hostIDSeedRandom != null && sessionSeedRandom != null)
			{
				seeds = new LevelSeeds((int)Builder.BuildSeed, hostIDSeedRandom.Seed, sessionSeedRandom.Seed);
			}
			else
			{
				if (activeExpedition.Seeds == null)
				{
					return false;
				}
				activeExpedition.GetSeeds(out var hostIDSeed, out var sessionSeed);
				seeds = new LevelSeeds(activeExpedition.Seeds.BuildSeed, hostIDSeed, sessionSeed);
			}
			id = new LevelId(rundownId, tier, index);
			return id.IsValid;
		}
		catch (Exception)
		{
			id = default(LevelId);
			seeds = default(LevelSeeds);
			return false;
		}
	}

	public static System.Collections.Generic.List<(LevelId Id, string Label)> Expeditions()
	{
		System.Collections.Generic.List<(LevelId, string)> list = new System.Collections.Generic.List<(LevelId, string)>();
		Il2CppStructArray<uint> activeRundownIds = Global.ActiveRundownIds;
		if (activeRundownIds == null)
		{
			return list;
		}
		foreach (uint item2 in activeRundownIds)
		{
			RundownDataBlock block = GameDataBlockBase<RundownDataBlock>.GetBlock(item2);
			if (block == null)
			{
				continue;
			}
			Il2CppSystem.Collections.Generic.List<ExpeditionInTierData>[] array = new Il2CppSystem.Collections.Generic.List<ExpeditionInTierData>[5] { block.TierA, block.TierB, block.TierC, block.TierD, block.TierE };
			for (int i = 0; i < array.Length; i++)
			{
				Il2CppSystem.Collections.Generic.List<ExpeditionInTierData> list2 = array[i];
				if (list2 == null)
				{
					continue;
				}
				for (int j = 0; j < list2.Count; j++)
				{
					ExpeditionInTierData expeditionInTierData = list2[j];
					if (expeditionInTierData != null && expeditionInTierData.Enabled && expeditionInTierData.LevelLayoutData != 0)
					{
						string text = (expeditionInTierData.Descriptive?.Prefix ?? "") + ((expeditionInTierData.Descriptive != null && expeditionInTierData.Descriptive.SkipExpNumberInName) ? "" : (j + 1).ToString(CultureInfo.InvariantCulture));
						string item = ((text.Length >= 4 && text[0] == 'R' && char.IsDigit(text[1]) && text.Contains((char)(65 + i))) ? text : "");
						list.Add((new LevelId(item2, i + 1, j), item));
					}
				}
			}
		}
		return list;
	}

	public static bool TryFindLevel(string label, out LevelId id)
	{
		id = default(LevelId);
		if (string.IsNullOrWhiteSpace(label))
		{
			return false;
		}
		foreach (var item in Expeditions())
		{
			var (levelId, _) = item;
			if (string.Equals(item.Label, label.Trim(), StringComparison.OrdinalIgnoreCase))
			{
				id = levelId;
				return true;
			}
		}
		return false;
	}

	public static bool FindStandSpot(Vector3 origin, float yaw, float clearance, bool preferBehind, out Vector3 spot, out int tried)
	{
		int mASK_WORLD = LayerManager.MASK_WORLD;
		for (tried = 0; tried < StandSpots.Count; tried++)
		{
			StandSpots.Offset(tried, yaw, clearance, preferBehind, out var x, out var z);
			if (TrySnap(origin + new Vector3(x, 0f, z), 0.6f, out var snapped) && !(Mathf.Abs(snapped.y - origin.y) > 1.2f))
			{
				if (Physics.Raycast(snapped + Vec.Up * 1f, Vec.Down, out var hitInfo, 2f, mASK_WORLD, QueryTriggerInteraction.Ignore))
				{
					snapped = hitInfo.point;
				}
				if (!Physics.CheckCapsule(snapped + Vec.Up * 0.45f, snapped + Vec.Up * 1.45f, 0.3f, mASK_WORLD, QueryTriggerInteraction.Ignore) && !Physics.Linecast(origin + Vec.Up * 1f, snapped + Vec.Up * 1f, mASK_WORLD, QueryTriggerInteraction.Ignore))
				{
					spot = snapped;
					return true;
				}
			}
		}
		spot = origin;
		return false;
	}

	internal static void ReadDimensions()
	{
		ulong num = 0uL;
		LG_Floor currentFloor = Builder.CurrentFloor;
		Il2CppSystem.Collections.Generic.List<Dimension> list = ((currentFloor == null || currentFloor.WasCollected) ? null : currentFloor.m_dimensions);
		if (list != null)
		{
			Il2CppSystem.Collections.Generic.List<Dimension>.Enumerator enumerator = list.GetEnumerator();
			while (enumerator.MoveNext())
			{
				Dimension current = enumerator.Current;
				if (current != null && !current.WasCollected)
				{
					int dimensionIndex = (int)current.DimensionIndex;
					if (dimensionIndex >= 0 && dimensionIndex < 64)
					{
						num |= (ulong)(1L << dimensionIndex);
					}
				}
			}
		}
		SetDimensions(num);
		if (num == 0L)
		{
			Plugin.Logger.Error("core-built-level-lists-no-dimension-lg", "The built level lists no dimension (LG_Floor.m_dimensions); course node lookups find nothing in this level.");
		}
	}

	public static bool TryZone(int dimension, int layer, int localIndex, out LG_Zone? zone)
	{
		zone = null;
		LG_Floor currentFloor = Builder.CurrentFloor;
		if (currentFloor == null || currentFloor.WasCollected || dimension < 0 || layer < 0 || localIndex < 0)
		{
			return false;
		}
		if (!currentFloor.TryGetZoneByLocalIndex((eDimensionIndex)dimension, (LG_LayerType)layer, (eLocalZoneIndex)localIndex, out var zone2) || zone2 == null || zone2.WasCollected)
		{
			return false;
		}
		zone = zone2;
		return true;
	}

	public static int AreaCount(LG_Zone zone)
	{
		return zone.m_areas?.Count ?? 0;
	}

	public static bool TryAreaCentre(LG_Zone zone, int index, out Vector3 centre)
	{
		centre = default(Vector3);
		Il2CppSystem.Collections.Generic.List<LG_Area> areas = zone.m_areas;
		if (areas == null || index < 0 || index >= areas.Count)
		{
			return false;
		}
		AIG_CourseNode aIG_CourseNode = areas[index]?.m_courseNode;
		if (aIG_CourseNode == null || aIG_CourseNode.WasCollected)
		{
			return false;
		}
		centre = aIG_CourseNode.Position;
		return true;
	}
}
