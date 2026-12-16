using GameData;
using UnityEngine;

namespace ForgeCore;

public sealed class MarkerSpawn
{
	public LG_MarkerSpawner Marker { get; }

	public ExpeditionFunction Function { get; }

	public float RandomSel { get; }

	public float RandomRot { get; }

	public float RandomRotNoise { get; }

	public bool FunctionWasSpawned { get; internal set; }

	public GameObject? SpawnedObject { get; internal set; }

	public bool Result { get; internal set; }

	public MarkerSpawn(LG_MarkerSpawner marker, ExpeditionFunction function, float randomSel, float randomRot, float randomRotNoise)
	{
		Marker = marker;
		Function = function;
		RandomSel = randomSel;
		RandomRot = randomRot;
		RandomRotNoise = randomRotNoise;
	}
}
