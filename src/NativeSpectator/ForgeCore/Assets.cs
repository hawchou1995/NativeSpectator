using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace ForgeCore;

public static class Assets
{
	private sealed class Loaded
	{
		internal string? File;

		internal long Length;

		internal string? Id;

		internal AssetBundle Bundle;

		internal string Hash()
		{
			return Id ?? (Id = FileSha256(File));
		}
	}

	private static readonly List<Loaded> Bundles = new List<Loaded>();

	private static readonly Dictionary<string, Dictionary<string, string[]>> Manifests = new Dictionary<string, Dictionary<string, string[]>>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, (long Length, DateTime Written, string Hash)> FileHashes = new Dictionary<string, (long, DateTime, string)>(StringComparer.OrdinalIgnoreCase);

	public static AssetBundle? Load(string modId, string path)
	{
		string fullPath = Path.GetFullPath(path);
		if (!File.Exists(fullPath))
		{
			return Fail<AssetBundle>(modId, "core-asset-bundle-missing", "Asset bundle " + fullPath + " is missing.");
		}
		try
		{
			Loaded loaded = new Loaded
			{
				File = fullPath,
				Length = new FileInfo(fullPath).Length
			};
			AssetBundle assetBundle = Find(loaded);
			if ((object)assetBundle != null)
			{
				return assetBundle;
			}
			AssetBundle assetBundle2 = AssetBundle.LoadFromFile(fullPath);
			if (assetBundle2 == null)
			{
				return Fail<AssetBundle>(modId, "core-asset-bundle-not-loaded", "Asset bundle " + fullPath + " could not be loaded (damaged, or built for another Unity version).");
			}
			loaded.Bundle = Keep(assetBundle2);
			Bundles.Add(loaded);
			return assetBundle2;
		}
		catch (Exception ex)
		{
			return Fail<AssetBundle>(modId, "core-asset-bundle-load-failed", "Asset bundle " + fullPath + " could not be loaded: " + ex);
		}
	}

	public static AssetBundle? LoadBytes(string modId, string key, byte[] bytes)
	{
		if (bytes == null || bytes.Length == 0)
		{
			return Fail<AssetBundle>(modId, "core-asset-bundle-no-bytes", "Asset bundle " + key + " has no bytes.");
		}
		Loaded loaded = new Loaded
		{
			Length = bytes.Length,
			Id = Hash.Sha256Hex(bytes)
		};
		AssetBundle assetBundle = Find(loaded);
		if ((object)assetBundle != null)
		{
			return assetBundle;
		}
		try
		{
			AssetBundle assetBundle2 = AssetBundle.LoadFromMemory(bytes);
			if (assetBundle2 == null)
			{
				return Fail<AssetBundle>(modId, "core-asset-bundle-bytes-not-loaded", "Asset bundle " + key + " could not be loaded from its bytes.");
			}
			loaded.Bundle = Keep(assetBundle2);
			Bundles.Add(loaded);
			return assetBundle2;
		}
		catch (Exception ex)
		{
			return Fail<AssetBundle>(modId, "core-asset-bundle-load-failed", "Asset bundle " + key + " could not be loaded: " + ex);
		}
	}

	private static AssetBundle? Find(Loaded wanted)
	{
		Bundles.RemoveAll((Loaded loaded) => loaded.Bundle == null || loaded.Bundle.WasCollected);
		foreach (Loaded bundle in Bundles)
		{
			if (bundle.Length == wanted.Length && ((wanted.File != null && string.Equals(bundle.File, wanted.File, StringComparison.OrdinalIgnoreCase)) || bundle.Hash() == wanted.Hash()))
			{
				return bundle.Bundle;
			}
		}
		return null;
	}

	internal static byte[] Embedded(string resource)
	{
		return Embedded(typeof(Assets).Assembly, resource);
	}

	public static byte[] Embedded(Assembly assembly, string resource)
	{
		using Stream stream = assembly.GetManifestResourceStream(resource);
		if (stream == null)
		{
			return Array.Empty<byte>();
		}
		byte[] array = new byte[stream.Length];
		stream.Read(array, 0, array.Length);
		return array;
	}

	public static BundleLoad LoadAsync(string modId, string path, string? expectedDigest = null)
	{
		try
		{
			string fullPath = Path.GetFullPath(path);
			if (!File.Exists(fullPath))
			{
				return BundleLoad.Failed(modId, "core-asset-bundle-missing", "Asset bundle " + fullPath + " is missing.");
			}
			string[] array = Dependencies(fullPath);
			string[] array2 = array;
			foreach (string text in array2)
			{
				if (!File.Exists(text))
				{
					return BundleLoad.Failed(modId, "core-asset-bundle-dependency-missing", "Asset bundle " + fullPath + " needs " + text + ", which is missing.");
				}
			}
			if (expectedDigest != null && !string.Equals(Digest(fullPath), expectedDigest, StringComparison.OrdinalIgnoreCase))
			{
				return BundleLoad.Failed(modId, "core-asset-bundle-changed", "Asset bundle " + fullPath + " or a bundle it needs changed after it was registered.");
			}
			SharedBundle[] array3 = new SharedBundle[array.Length];
			for (int j = 0; j < array3.Length; j++)
			{
				array3[j] = SharedBundle.Take(array[j]);
			}
			return new BundleLoad(modId, fullPath, AssetBundle.LoadFromFileAsync(fullPath), array3);
		}
		catch (Exception ex)
		{
			return BundleLoad.Failed(modId, "core-asset-bundle-load-failed", "Asset bundle " + path + " could not be loaded: " + ex);
		}
	}

	public static string[] Dependencies(string path)
	{
		string fullPath = Path.GetFullPath(path);
		string text = Path.GetDirectoryName(fullPath) ?? "";
		string text2 = Path.Combine(text, Path.GetFileName(text) + ".manifest");
		if (!Manifests.TryGetValue(text2, out Dictionary<string, string[]> value))
		{
			value = (Manifests[text2] = ReadManifest(text2));
		}
		if (!value.TryGetValue(Path.GetFileName(fullPath), out var value2))
		{
			return Array.Empty<string>();
		}
		string[] array = new string[value2.Length];
		for (int i = 0; i < value2.Length; i++)
		{
			array[i] = Path.Combine(text, value2[i]);
		}
		return array;
	}

	public static string Digest(string path)
	{
		string text = FileSha256(path);
		string[] array = Dependencies(path);
		if (array.Length == 0)
		{
			return text;
		}
		StringBuilder stringBuilder = new StringBuilder(text);
		string[] array2 = array;
		foreach (string path2 in array2)
		{
			stringBuilder.Append('\n').Append(Path.GetFileName(path2)).Append(' ')
				.Append(FileSha256(path2));
		}
		return Hash.Sha256Hex(stringBuilder.ToString());
	}

	private static string FileSha256(string path)
	{
		FileInfo fileInfo = new FileInfo(Path.GetFullPath(path));
		DateTime lastWriteTimeUtc = fileInfo.LastWriteTimeUtc;
		if (FileHashes.TryGetValue(fileInfo.FullName, out (long, DateTime, string) value) && value.Item1 == fileInfo.Length && value.Item2 == lastWriteTimeUtc)
		{
			return value.Item3;
		}
		string text;
		using (FileStream stream = fileInfo.OpenRead())
		{
			text = Hash.Sha256Hex(stream);
		}
		FileHashes[fileInfo.FullName] = (fileInfo.Length, lastWriteTimeUtc, text);
		return text;
	}

	private static Dictionary<string, string[]> ReadManifest(string file)
	{
		Dictionary<string, string[]> table = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
		if (!File.Exists(file))
		{
			return table;
		}
		string[] array = File.ReadAllLines(file);
		if (Array.FindIndex(array, (string line) => line.Trim() == "AssetBundleManifest:") < 0)
		{
			throw new InvalidDataException(file + " is not a Unity manifest.");
		}
		List<string> current = null;
		string bundle = null;
		string[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			string text = array2[i].Trim();
			if (text.StartsWith("Name: ", StringComparison.Ordinal))
			{
				Close();
				bundle = text.Substring(6).Trim();
				current = new List<string>();
			}
			else if (current != null && text.StartsWith("Dependency_", StringComparison.Ordinal))
			{
				int num = text.IndexOf(": ", StringComparison.Ordinal);
				if (num > 0)
				{
					current.Add(text.Substring(num + 2).Trim());
				}
			}
		}
		Close();
		return table;
		void Close()
		{
			if (bundle != null)
			{
				table[bundle] = current.ToArray();
			}
		}
	}

	public static T? Get<T>(string modId, AssetBundle bundle, string name) where T : UnityEngine.Object
	{
		if (bundle == null)
		{
			throw new ArgumentNullException("bundle");
		}
		try
		{
			UnityEngine.Object @object = bundle.LoadAsset(name, Il2CppType.Of<T>());
			T val = ((@object == null) ? null : @object.TryCast<T>());
			if (val != null)
			{
				Keep(val);
				return val;
			}
			return Fail<T>(modId, "core-asset-not-in-bundle", "Asset " + name + " (" + typeof(T).Name + ") is not in bundle " + bundle.name + ".");
		}
		catch (Exception ex)
		{
			return Fail<T>(modId, "core-asset-read-failed", "Asset " + name + " could not be read from bundle " + bundle.name + ": " + ex);
		}
	}

	public static T Keep<T>(T asset) where T : UnityEngine.Object
	{
		if (asset == null)
		{
			throw new ArgumentNullException("asset");
		}
		T val = asset;
		val.hideFlags = asset.hideFlags | HideFlags.DontUnloadUnusedAsset;
		return asset;
	}

	internal static T? Fail<T>(string modId, string code, string message) where T : class
	{
		Log.For(modId).ErrorOnce(code, message);
		return null;
	}
}
