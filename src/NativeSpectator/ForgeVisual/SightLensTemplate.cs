using UnityEngine;

namespace ForgeVisual;

public sealed class SightLensTemplate
{
	internal bool InFlight;

	public string Key { get; }

	public string Prefab { get; }

	public string Shader { get; }

	public SightLensState State { get; internal set; }

	public Material? Material { get; internal set; }

	public string? Failure { get; internal set; }

	internal AssetBundleName Bundle { get; }

	internal AssetBundleShard Shard { get; }

	internal string? Node { get; }

	internal SightLensTemplate(string key, string prefab, AssetBundleName bundle, AssetBundleShard shard, string? node, string shader)
	{
		Key = key;
		Prefab = prefab;
		Bundle = bundle;
		Shard = shard;
		Node = node;
		Shader = shader;
	}
}
