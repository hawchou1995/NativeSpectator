using System;
using Il2CppSystem;
using UnityEngine;

namespace ForgeCore;

public sealed class BundleLoad
{
	private readonly string _modId;

	private readonly string _path;

	private AssetBundleCreateRequest? _request;

	private AssetBundle? _bundle;

	private SharedBundle[] _dependencies;

	public bool IsDone
	{
		get
		{
			if (_request == null)
			{
				return true;
			}
			if (!_request.isDone)
			{
				return false;
			}
			SharedBundle[] dependencies = _dependencies;
			for (int i = 0; i < dependencies.Length; i++)
			{
				if (!dependencies[i].IsDone)
				{
					return false;
				}
			}
			_bundle = _request.assetBundle;
			_request = null;
			if (_bundle == null)
			{
				Assets.Fail<AssetBundle>(_modId, "core-asset-bundle-not-loaded", "Asset bundle " + _path + " could not be loaded (damaged, or built for another Unity version).");
				Unload();
				return true;
			}
			dependencies = _dependencies;
			foreach (SharedBundle sharedBundle in dependencies)
			{
				if (sharedBundle.Bundle == null)
				{
					Assets.Fail<AssetBundle>(_modId, "core-asset-bundle-dependency-not-loaded", "Asset bundle " + _path + " needs " + sharedBundle.Path + ", which could not be loaded.");
					Unload();
					break;
				}
			}
			return true;
		}
	}

	public AssetBundle? Bundle
	{
		get
		{
			if (!IsDone)
			{
				return null;
			}
			return _bundle;
		}
	}

	internal BundleLoad(string modId, string path, AssetBundleCreateRequest request, SharedBundle[] dependencies)
	{
		_modId = modId;
		_path = path;
		_request = request;
		_dependencies = dependencies;
	}

	private BundleLoad(string modId, string code, string message)
	{
		Assets.Fail<AssetBundle>(modId, code, message);
		_modId = modId;
		_path = "";
		_dependencies = System.Array.Empty<SharedBundle>();
	}

	internal static BundleLoad Failed(string modId, string code, string message)
	{
		return new BundleLoad(modId, code, message);
	}

	public AssetBundleRequest LoadAssetAsync(string name, Il2CppSystem.Type type)
	{
		AssetBundle assetBundle = Bundle ?? throw new System.InvalidOperationException("Asset bundle " + _path + " is not loaded.");
		if (!assetBundle.Contains(name))
		{
			SharedBundle[] dependencies = _dependencies;
			foreach (SharedBundle sharedBundle in dependencies)
			{
				if (sharedBundle.Bundle.Contains(name))
				{
					return sharedBundle.Bundle.LoadAssetAsync(name, type);
				}
			}
		}
		return assetBundle.LoadAssetAsync(name, type);
	}

	public void Unload()
	{
		_bundle?.Unload(unloadAllLoadedObjects: true);
		_bundle = null;
		SharedBundle[] dependencies = _dependencies;
		for (int i = 0; i < dependencies.Length; i++)
		{
			dependencies[i].Release();
		}
		_dependencies = System.Array.Empty<SharedBundle>();
	}
}
