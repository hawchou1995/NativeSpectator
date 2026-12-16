using LevelGeneration;
using UnityEngine;

namespace ForgeCore;

public sealed class PrefabBuild
{
	public LG_PrefabSpawner Spawner { get; }

	public GameObject? Built { get; internal set; }

	public PrefabBuild(LG_PrefabSpawner spawner)
	{
		Spawner = spawner;
	}
}
