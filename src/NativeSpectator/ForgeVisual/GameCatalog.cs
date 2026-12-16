using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal static class GameCatalog
{
	private const string FxEffects = "Assets/AssetPrefabs/FX_Effects/";

	private const string Muzzle = "Assets/AssetPrefabs/Effects/Weapon/MuzzleFlash/";

	internal static readonly IReadOnlyList<GameEffect> All = new GameEffect[28]
	{
		Pooled("FX_Tripmine", "Assets/AssetPrefabs/FX_Effects/FX_Tripmine.prefab"),
		Pooled("FX_TripmineGlue", "Assets/AssetPrefabs/FX_Effects/FX_TripmineGlue.prefab"),
		Pooled("FX_Tracer", "Assets/AssetPrefabs/FX_Effects/FX_Tracer.prefab")with
		{
			Line = true
		},
		Pooled("FX_BulletImpact_Concrete"),
		Pooled("FX_BulletImpact_Metal"),
		Pooled("FX_BulletImpact_SheetMetal"),
		Pooled("FX_BulletImpact_Glass"),
		Pooled("FX_BulletImpact_Wood"),
		Pooled("FX_BulletImpact_Plastic"),
		Pooled("FX_BulletImpact_Mud"),
		Pooled("FX_BulletImpact_Gravel"),
		Pooled("FX_3D Blood Impact"),
		Pooled("FXC_MeshBloodBomb"),
		Pooled("FX_TorchCutting"),
		Pooled("FX_ElevatorSparks"),
		Pooled("FX_LockMelter"),
		Pooled("FX_InfectionSpit"),
		Resource("fxc_flyerdeath"),
		Resource("fxc_flyerbigdeath"),
		Resource("fx_flyer_teleport"),
		Resource("fx_flyer_big_teleport"),
		Resource("fxc_fleshbulb_pop"),
		Resource("fxc_fleshbulb_pop_boss"),
		Flash("AssaultRifle_MuzzleFlash_3RD"),
		Flash("Pistol_MuzzleFlash_3RD"),
		Flash("Shotgun_MuzzleFlash_3RD"),
		Flash("SubMachine_MuzzleFlash_3RD"),
		Flash("Sentrygun_MuzzleFlash_3RD")
	};

	private static readonly Dictionary<string, GameEffect> ByName = Index();

	internal static bool TryGet(string? name, out GameEffect effect)
	{
		effect = null;
		if (name != null)
		{
			return ByName.TryGetValue(name, out effect);
		}
		return false;
	}

	private static Dictionary<string, GameEffect> Index()
	{
		Dictionary<string, GameEffect> dictionary = new Dictionary<string, GameEffect>(StringComparer.Ordinal);
		foreach (GameEffect item in All)
		{
			string text = VisualNames.CheckItem(item.Item);
			if (text != null)
			{
				throw new InvalidOperationException("Game catalog entry " + item.Native + ": " + text);
			}
			if (!dictionary.TryAdd(item.Name, item))
			{
				throw new InvalidOperationException("Game catalog lists " + item.Name + " twice.");
			}
		}
		return dictionary;
	}

	private static string Item(string native)
	{
		return native.Replace(' ', '_');
	}

	private static GameEffect Pooled(string prefab, string? path = null)
	{
		return new GameEffect(Item(prefab), GameSource.PreloadedPool, prefab, path, Line: false);
	}

	private static GameEffect Resource(string path)
	{
		return new GameEffect(Item(path), GameSource.ResourcePrefab, path, null, Line: false);
	}

	private static GameEffect Flash(string stem)
	{
		return new GameEffect(Item(stem), GameSource.MuzzleFlash, "Assets/AssetPrefabs/Effects/Weapon/MuzzleFlash/" + stem + ".prefab", "Assets/AssetPrefabs/Effects/Weapon/MuzzleFlash/" + stem + ".prefab", Line: false);
	}
}
