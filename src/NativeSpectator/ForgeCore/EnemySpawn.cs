using System;
using AIGraph;
using Agents;
using Enemies;
using GameData;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace ForgeCore;

public static class EnemySpawn
{
	private const string SquidBossBasePrefab = "Assets/AssetPrefabs/Characters/Enemies/Bases/SquidBossBase";

	private static readonly string[] SquidBossAnchors = new string[4] { "StartArea", "TopArea", "MidArea", "BotArea" };

	public static bool Ready
	{
		get
		{
			EnemyAllocator current = EnemyAllocator.Current;
			if ((object)current != null)
			{
				return !current.WasCollected;
			}
			return false;
		}
	}

	public static EnemyAgent? Request(uint enemyId, AIG_CourseNode node, AgentMode mode, Vector3 position, Quaternion rotation)
	{
		if (!Ready)
		{
			return null;
		}
		return EnemyAllocator.Current.SpawnEnemy(enemyId, node, mode, position, rotation);
	}

	public static SpawnRefusal Preflight(uint enemyId, out string? detail)
	{
		detail = null;
		EnemyDataBlock block = GameDataBlockBase<EnemyDataBlock>.GetBlock(enemyId);
		if (block == null)
		{
			return SpawnRefusal.EnemyTypeMissing;
		}
		if (block.BasePrefabs == null)
		{
			return SpawnRefusal.None;
		}
		List<string>.Enumerator enumerator = block.BasePrefabs.GetEnumerator();
		while (enumerator.MoveNext())
		{
			string current = enumerator.Current;
			if (current == null || !current.StartsWith("Assets/AssetPrefabs/Characters/Enemies/Bases/SquidBossBase", StringComparison.Ordinal))
			{
				continue;
			}
			string[] squidBossAnchors = SquidBossAnchors;
			foreach (string text in squidBossAnchors)
			{
				if (GameObject.Find(text) == null)
				{
					detail = text;
					return SpawnRefusal.ArenaMissing;
				}
			}
		}
		return SpawnRefusal.None;
	}

	public static bool TryCollisionRadius(uint enemyId, out float radius)
	{
		radius = 0f;
		EnemyDataBlock block = GameDataBlockBase<EnemyDataBlock>.GetBlock(enemyId);
		EnemyBalancingDataBlock enemyBalancingDataBlock = ((block == null) ? null : GameDataBlockBase<EnemyBalancingDataBlock>.GetBlock(block.BalancingDataId));
		if (enemyBalancingDataBlock == null)
		{
			return false;
		}
		radius = enemyBalancingDataBlock.EnemyCollisionRadius;
		return true;
	}
}
