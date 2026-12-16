using System;
using System.Collections.Generic;
using AssetShards;
using GTFO.API;
using GameData;
using Gear;
using UnityEngine;

namespace ForgeCore;

internal static class GearEffectAssets
{
	private sealed class ShardLoad
	{
		internal bool Done;

		internal long StartedMs = Environment.TickCount64;
	}

	public const string TracerPath = "Assets/AssetPrefabs/FX_Effects/FX_Tracer.prefab";

	public const string SentryFlashPath = "Assets/AssetPrefabs/Effects/Weapon/MuzzleFlash/Sentrygun_MuzzleFlash_3RD.prefab";

	private const long AbandonedMs = 60000L;

	private static readonly Dictionary<string, ShardLoad> Loads = new Dictionary<string, ShardLoad>(StringComparer.Ordinal);

	public static GearAssetReading Prepare(GearIDRange gear)
	{
		ArgumentNullException.ThrowIfNull(gear, "gear");
		WeaponMuzzleFlashDataBlock block = GameDataBlockBase<WeaponMuzzleFlashDataBlock>.GetBlock(gear.GetCompID(eGearComponent.MuzzleFlash));
		if (block == null)
		{
			return new GearAssetReading(GearAssetStatus.Ready, "no-muzzle-flash-block id=" + gear.GetCompID(eGearComponent.MuzzleFlash));
		}
		string text = GameAssets.ShardName(block.AssetBundleName, block.AssetBundleShard);
		GearAssetStatus gearAssetStatus = GearAssetStatus.Ready;
		string[] array = new string[2] { block.muzzleFlashFPS, block.muzzleFlash3RD };
		foreach (string text2 in array)
		{
			if (!string.IsNullOrEmpty(text2) && !AssetAPI.ContainsAsset(text2))
			{
				GearAssetReading result = Request(block, text, text2);
				if (result.Status == GearAssetStatus.Failed)
				{
					return result;
				}
				gearAssetStatus = GearAssetStatus.Loading;
			}
		}
		if (gearAssetStatus == GearAssetStatus.Ready)
		{
			Loads.Remove(text);
		}
		string text3 = "muzzle-flash fps=" + block.muzzleFlashFPS + " 3rd=" + block.muzzleFlash3RD;
		if (gearAssetStatus != 0)
		{
			return new GearAssetReading(gearAssetStatus, text3);
		}
		if (BulletWeapon.s_tracerPool == null && !AssetAPI.ContainsAsset("Assets/AssetPrefabs/FX_Effects/FX_Tracer.prefab"))
		{
			return Missing("Assets/AssetPrefabs/FX_Effects/FX_Tracer.prefab");
		}
		return new GearAssetReading(gearAssetStatus, text3 + " tracer=Assets/AssetPrefabs/FX_Effects/FX_Tracer.prefab");
	}

	public static GearAssetReading PrepareSentry()
	{
		if (!AssetAPI.ContainsAsset("Assets/AssetPrefabs/Effects/Weapon/MuzzleFlash/Sentrygun_MuzzleFlash_3RD.prefab"))
		{
			return Missing("Assets/AssetPrefabs/Effects/Weapon/MuzzleFlash/Sentrygun_MuzzleFlash_3RD.prefab");
		}
		if (!AssetAPI.ContainsAsset("Assets/AssetPrefabs/FX_Effects/FX_Tracer.prefab"))
		{
			return Missing("Assets/AssetPrefabs/FX_Effects/FX_Tracer.prefab");
		}
		return new GearAssetReading(GearAssetStatus.Ready, "sentry-flash=Assets/AssetPrefabs/Effects/Weapon/MuzzleFlash/Sentrygun_MuzzleFlash_3RD.prefab tracer=Assets/AssetPrefabs/FX_Effects/FX_Tracer.prefab");
	}

	private static GearAssetReading Missing(string path)
	{
		return new GearAssetReading(GearAssetStatus.Failed, "effect-asset-not-loaded: asset=" + path + " startupAssetsLoaded=" + AssetShardManager.StartupAssetsIsLoaded);
	}

	private static GearAssetReading Request(WeaponMuzzleFlashDataBlock flash, string shard, string path)
	{
		if (Loads.TryGetValue(shard, out ShardLoad value) && !value.Done && Environment.TickCount64 - value.StartedMs > 60000)
		{
			Loads.Remove(shard);
			value = null;
		}
		if (value != null)
		{
			if (!value.Done)
			{
				return new GearAssetReading(GearAssetStatus.Loading);
			}
			Loads.Remove(shard);
			return new GearAssetReading(GearAssetStatus.Failed, "shard-loaded-without-asset: shard=" + shard + " asset=" + path);
		}
		GameShardState gameShardState = GameAssets.ReadShard(shard);
		if (gameShardState.HasManifest || (gameShardState.HasCount && gameShardState.Count > 0))
		{
			return new GearAssetReading(GearAssetStatus.Loading);
		}
		ShardLoad started = new ShardLoad();
		Loads[shard] = started;
		Action<AsyncOperation> done = delegate
		{
			started.Done = true;
		};
		try
		{
			GameAssets.LoadShard(flash.AssetBundleName, flash.AssetBundleShard, done);
		}
		catch (Exception ex)
		{
			Loads.Remove(shard);
			return new GearAssetReading(GearAssetStatus.Failed, "load-threw: shard=" + shard + " " + ex.GetType().Name);
		}
		return new GearAssetReading(GearAssetStatus.Loading);
	}
}
