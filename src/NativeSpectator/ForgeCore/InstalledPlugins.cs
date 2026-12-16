using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Unity.IL2CPP;

namespace ForgeCore;

public static class InstalledPlugins
{
	private static readonly Lazy<IReadOnlyList<PluginPrint>> Plugins = new Lazy<IReadOnlyList<PluginPrint>>(ReadPlugins);

	private static readonly Lazy<IReadOnlyList<ContentPrint>> Content = new Lazy<IReadOnlyList<ContentPrint>>(ReadContent);

	private static readonly Lazy<string> PluginsFingerprint = new Lazy<string>(delegate
	{
		Fingerprint fingerprint = new Fingerprint();
		foreach (PluginPrint item in Plugins.Value)
		{
			fingerprint.Add(item.Guid, item.Version + "|" + item.DllHash);
		}
		return fingerprint.Hex();
	});

	public static IReadOnlyList<PluginPrint> List()
	{
		return Plugins.Value;
	}

	private static IReadOnlyList<PluginPrint> ReadPlugins()
	{
		List<PluginPrint> list = new List<PluginPrint>();
		foreach (PluginInfo value in IL2CPPChainloader.Instance.Plugins.Values)
		{
			string dllHash = "";
			try
			{
				using FileStream stream = File.OpenRead(value.Location);
				dllHash = Hash.Sha256Hex(stream);
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-plugin-could-not-be-hashed-dll", "Plugin " + value.Metadata.GUID + " could not be hashed (" + value.Location + "); its DLL hash is empty: " + ex);
			}
			list.Add(new PluginPrint(value.Metadata.GUID, value.Metadata.Version.ToString(), dllHash));
		}
		list.Sort((PluginPrint a, PluginPrint b) => string.CompareOrdinal(a.Guid, b.Guid));
		return list;
	}

	public static IReadOnlyList<ContentPrint> ContentPrints()
	{
		return Content.Value;
	}

	private static IReadOnlyList<ContentPrint> ReadContent()
	{
		List<ContentPrint> list = new List<ContentPrint>();
		string[] directories;
		try
		{
			directories = Directory.GetDirectories(Paths.PluginPath);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("core-plugins-folder-could-not-be-listed", "The plugins folder could not be listed for content fingerprints: " + ex.Message);
			return list;
		}
		Array.Sort(directories, (IComparer<string>?)StringComparer.Ordinal);
		string[] array = directories;
		foreach (string text in array)
		{
			string text2 = Path.Combine(text, "forge");
			if (Directory.Exists(text2))
			{
				try
				{
					list.Add(new ContentPrint(Path.GetFileName(text), ForgeCore.Fingerprint.OfFolder(text2)));
				}
				catch (Exception ex2)
				{
					Plugin.Logger.ErrorOnce("core-content-could-not-be-fingerprinted", "The content of " + text + " could not be fingerprinted: " + ex2.Message);
				}
			}
		}
		return list;
	}

	public static string Fingerprint()
	{
		return PluginsFingerprint.Value;
	}
}
