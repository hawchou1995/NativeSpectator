using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeCore;

internal sealed class SharedBundle
{
	private static readonly Dictionary<string, SharedBundle> Loaded = new Dictionary<string, SharedBundle>(StringComparer.OrdinalIgnoreCase);

	private AssetBundleCreateRequest? _request;

	private int _users;

	internal string Path { get; }

	internal AssetBundle? Bundle { get; private set; }

	internal bool IsDone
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
			Bundle = _request.assetBundle;
			_request = null;
			return true;
		}
	}

	private SharedBundle(string path)
	{
		Path = path;
		_request = AssetBundle.LoadFromFileAsync(path);
	}

	internal static SharedBundle Take(string path)
	{
		if (!Loaded.TryGetValue(path, out SharedBundle value))
		{
			Loaded.Add(path, value = new SharedBundle(path));
		}
		value._users++;
		return value;
	}

	internal void Release()
	{
		if (--_users <= 0)
		{
			Loaded.Remove(Path);
			Bundle?.Unload(unloadAllLoadedObjects: true);
			Bundle = null;
		}
	}
}
