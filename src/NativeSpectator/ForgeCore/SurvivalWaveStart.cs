using AIGraph;
using UnityEngine;

namespace ForgeCore;

public sealed class SurvivalWaveStart
{
	public AIG_CourseNode RefNode { get; set; }

	public uint SettingsId { get; }

	public uint PopulationDataId { get; }

	public SurvivalWaveSpawnType SpawnType { get; set; }

	public float SpawnDelay { get; }

	public float AreaDistance { get; }

	public Vector3 Position { get; set; }

	public bool PlayScreamOnSpawn { get; }

	public bool CustomSpawnDirection { get; }

	public Vector3 SpawnDirection { get; }

	public string? WorldEventFilter { get; set; }

	public bool Refused { get; private set; }

	public bool Result { get; internal set; }

	public SurvivalWaveStart(AIG_CourseNode refNode, uint settingsId, uint populationDataId, SurvivalWaveSpawnType spawnType, float spawnDelay, float areaDistance, Vector3 position, bool playScreamOnSpawn, bool customSpawnDirection, Vector3 spawnDirection, string? worldEventFilter)
	{
		RefNode = refNode;
		SettingsId = settingsId;
		PopulationDataId = populationDataId;
		SpawnType = spawnType;
		SpawnDelay = spawnDelay;
		AreaDistance = areaDistance;
		Position = position;
		PlayScreamOnSpawn = playScreamOnSpawn;
		CustomSpawnDirection = customSpawnDirection;
		SpawnDirection = spawnDirection;
		WorldEventFilter = worldEventFilter;
	}

	public void Refuse()
	{
		Refused = true;
	}
}
