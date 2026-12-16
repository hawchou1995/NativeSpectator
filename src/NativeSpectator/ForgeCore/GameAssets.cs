using System;
using AssetShards;
using GTFO.API;
using Il2CppSystem.Collections.Generic;
using UnityEngine;

namespace ForgeCore;

public static class GameAssets
{
	public static T? Get<T>(string path) where T : UnityEngine.Object
	{
		if (!AssetAPI.ContainsAsset(path))
		{
			return null;
		}
		T loadedAsset = AssetAPI.GetLoadedAsset<T>(path);
		if (!(loadedAsset == null) && !loadedAsset.WasCollected)
		{
			return loadedAsset;
		}
		return null;
	}

	public static GameShardState ReadShard(string shard)
	{
		Dictionary<string, AssetShardManifest> dictionary = AssetShardManager.s_loadedManifests ?? throw new InvalidOperationException("The native shard manifest table is unavailable.");
		Dictionary<string, int> dictionary2 = AssetShardManager.s_loadedShardDependencyCount ?? throw new InvalidOperationException("The native shard dependency table is unavailable.");
		bool flag = dictionary.ContainsKey(shard);
		AssetShardManifest assetShardManifest = (flag ? dictionary[shard] : null);
		bool flag2 = dictionary2.ContainsKey(shard);
		return new GameShardState(dictionary.Pointer, dictionary2.Pointer, assetShardManifest?.Pointer ?? IntPtr.Zero, flag, flag2, flag2 ? dictionary2[shard] : 0);
	}

	public static string ShardName(AssetBundleName bundle, AssetBundleShard shard)
	{
		return AssetShardManager.GetShardName(bundle, shard);
	}

	public static bool LoadShard(string shard, Action<AsyncOperation> done)
	{
		return AssetShardManager.LoadShardAsync(shard, done);
	}

	public static bool LoadShard(AssetBundleName bundle, AssetBundleShard shard, Action<AsyncOperation> done)
	{
		return AssetShardManager.LoadShardAsync(bundle, shard, done);
	}

	public static void IncreaseShardDependency(string shard)
	{
		AssetShardManager.IncreaseShardDependencyCount(shard);
	}

	public static void UnloadShard(string shard, string reason)
	{
		AssetShardManager.UnloadShardAsync(shard, null, reason);
	}
}
