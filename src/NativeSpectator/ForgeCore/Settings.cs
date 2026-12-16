using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;

namespace ForgeCore;

public static class Settings
{
	private static readonly Dictionary<string, ConfigFile> Files = new Dictionary<string, ConfigFile>(StringComparer.Ordinal);

	public static void Adopt(string modId, ConfigFile pluginConfig)
	{
		if (pluginConfig == null)
		{
			throw new ArgumentNullException("pluginConfig");
		}
		string fullPath = Path.GetFullPath(PathOf(modId));
		if (!string.Equals(Path.GetFullPath(pluginConfig.ConfigFilePath), fullPath, StringComparison.OrdinalIgnoreCase))
		{
			throw new ArgumentException("The configuration file of " + modId + " must be " + fullPath + ".", "pluginConfig");
		}
		lock (Files)
		{
			if (Files.TryGetValue(modId, out ConfigFile value) && value != pluginConfig)
			{
				throw new InvalidOperationException("The configuration file of " + modId + " is already open.");
			}
			Files[modId] = pluginConfig;
		}
	}

	public static ConfigFile For(string modId)
	{
		string configPath = PathOf(modId);
		lock (Files)
		{
			if (!Files.TryGetValue(modId, out ConfigFile value))
			{
				value = (Files[modId] = new ConfigFile(configPath, saveOnInit: true));
			}
			return value;
		}
	}

	private static string PathOf(string modId)
	{
		if (string.IsNullOrWhiteSpace(modId) || modId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
		{
			throw new ArgumentException("A mod ID is a plugin GUID usable as a file name.", "modId");
		}
		return Path.Combine(Paths.ConfigPath, modId + ".cfg");
	}

	public static ConfigEntry<T> Bind<T>(string modId, string section, string key, T value, string description, Action<T>? changed = null)
	{
		Action<T> changed2 = changed;
		string modId2 = modId;
		string section2 = section;
		string key2 = key;
		ConfigEntry<T> entry = For(modId2).Bind(section2, key2, value, description);
		if (changed2 != null)
		{
			entry.SettingChanged += delegate
			{
				try
				{
					changed2(entry.Value);
				}
				catch (Exception ex)
				{
					Log.For(modId2).Error("core-setting-change-handler-failed", "Setting " + section2 + "/" + key2 + " change handler failed: " + ex);
				}
			};
		}
		return entry;
	}

	public static void Batch(string modId, Action<ConfigFile> bind)
	{
		if (bind == null)
		{
			throw new ArgumentNullException("bind");
		}
		ConfigFile configFile = For(modId);
		bool saveOnConfigSet = configFile.SaveOnConfigSet;
		configFile.SaveOnConfigSet = false;
		try
		{
			bind(configFile);
		}
		finally
		{
			configFile.SaveOnConfigSet = saveOnConfigSet;
		}
		if (saveOnConfigSet)
		{
			configFile.Save();
		}
	}
}
