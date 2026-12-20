using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using ForgeCore;
using UnityEngine;

namespace ForgeVisual;

public static class Bundles
{
	private static readonly Dictionary<string, BundleHandle> Packs = new Dictionary<string, BundleHandle>(StringComparer.OrdinalIgnoreCase);

	public static IReadOnlyCollection<string> Names => Packs.Keys;

	[MethodImpl(MethodImplOptions.NoInlining)]
	public static BundleHandle? Register(string modId, string pack, string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return Fail(modId, pack, "no bundle path was given");
		}
		if (!Path.IsPathRooted(path))
		{
			string directoryName = Path.GetDirectoryName(Assembly.GetCallingAssembly().Location);
			if (directoryName != null)
			{
				path = Path.Combine(directoryName, path);
			}
		}
		string text = Refuse(modId, pack);
		if (text != null)
		{
			return Fail(modId, pack, text);
		}
		AssetBundle assetBundle = Assets.Load(modId, path);
		if (!(assetBundle == null))
		{
			return Adopt(modId, pack, assetBundle, path);
		}
		return Fail(modId, pack, "the bundle " + path + " could not be loaded (see the error above)");
	}

	public static BundleHandle? RegisterBytes(string modId, string pack, string key, byte[] bytes)
	{
		string text = Refuse(modId, pack);
		if (text != null)
		{
			return Fail(modId, pack, text);
		}
		AssetBundle assetBundle = Assets.LoadBytes(modId, key, bytes);
		if (!(assetBundle == null))
		{
			return Adopt(modId, pack, assetBundle, key);
		}
		return Fail(modId, pack, "the embedded bundle " + key + " could not be loaded (see the error above)");
	}

	internal static BundleHandle? RegisterBuiltIn(string key, byte[] bytes)
	{
		string text = Refuse("HawChow.NativeSpectator.Core", "Forge", builtIn: true);
		if (text != null)
		{
			return Fail("HawChow.NativeSpectator.Core", "Forge", text);
		}
		AssetBundle assetBundle = Assets.LoadBytes("HawChow.NativeSpectator.Core", key, bytes);
		if (!(assetBundle == null))
		{
			return Adopt("HawChow.NativeSpectator.Core", "Forge", assetBundle, key);
		}
		return Fail("HawChow.NativeSpectator.Core", "Forge", "the embedded bundle " + key + " could not be loaded (see the error above)");
	}

	public static bool TryGet(string pack, out BundleHandle bundle)
	{
		EffectBundle.Ensure(pack);
		return Packs.TryGetValue(pack ?? "", out bundle);
	}

	internal static bool Known(string pack)
	{
		return Packs.ContainsKey(pack);
	}

	private static string? Refuse(string modId, string pack, bool builtIn = false)
	{
		if (string.IsNullOrEmpty(modId))
		{
			return "no mod ID was given";
		}
		string text = VisualNames.CheckPack(pack, builtIn);
		if (text != null)
		{
			return text;
		}
		if (!Packs.TryGetValue(pack, out BundleHandle value))
		{
			return null;
		}
		return "pack " + pack + " is already registered by " + value.ModId;
	}

	private static BundleHandle? Adopt(string modId, string pack, AssetBundle bundle, string source)
	{
		ModelProfile modelProfile = null;
		if (bundle.Contains("ordnance-profile"))
		{
			TextAsset textAsset = Assets.Get<TextAsset>(modId, bundle, "ordnance-profile");
			if (textAsset == null)
			{
				return Fail(modId, pack, "its model profile could not be read");
			}
			modelProfile = ModelProfile.Read(textAsset.text, out string why);
			if (modelProfile == null)
			{
				return Fail(modId, pack, why);
			}
		}
		BundleHandle bundleHandle = new BundleHandle(modId, pack, bundle, source, modelProfile);
		if (bundleHandle.Failure != null)
		{
			return Fail(modId, pack, bundleHandle.Failure);
		}
		Packs.Add(pack, bundleHandle);
		Models.Index(bundleHandle);
		return bundleHandle;
	}

	private static BundleHandle? Fail(string modId, string pack, string why)
	{
		Log.For(string.IsNullOrEmpty(modId) ? "HawChow.NativeSpectator.Core" : modId).ErrorOnce("visual-pack-not-registered", "ForgeVisual pack " + pack + " was not registered: " + why + ".");
		return null;
	}
}
