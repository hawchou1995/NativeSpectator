using System;
using System.Reflection;
using BepInEx.Configuration;

namespace ForgeReplay;

// Reflection bridge to HawCore.HawSettings (no compile-time reference to HawCore).
// Both the integrated build and the external ForgeCore 1.2.1 build use the same code,
// so the global recording/key settings apply to every variant.
internal static class HawGlobalSettings
{
	internal const string ModuleId = "NativeSpectator";

	internal const string ModuleName = "原生观战";

	internal const string ModuleCategory = "辅助";

	internal const string ModuleDescription = "观战设置同步";

	internal static Type? FindLoadedHawSettings()
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			try
			{
				Type? type = assemblies[i].GetType("HawCore.HawSettings", throwOnError: false);
				if (type != null && type.IsClass && type.IsAbstract && type.IsSealed)
				{
					return type;
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private static readonly object HandleGate = new();

	private static HawModuleHandle? _handle;

	// Returns the shared HawModule handle (Config plus the live Active master switch) for the
	// NativeSpectator module, or null when HawCore is absent. The handle is cached so every
	// caller reads the same HawModule; HawModule.Active is read live on each check so the
	// HawCore master switch acts as a hot switch (EnabledChanged is not required).
	internal static HawModuleHandle? OpenHandle()
	{
		lock (HandleGate)
		{
			if (_handle != null)
			{
				return _handle;
			}
			try
			{
				Type? settings = FindLoadedHawSettings();
				if (settings == null)
				{
					return null;
				}
				MethodInfo? register = settings.GetMethod("Register", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(bool), typeof(bool) }, null);
				if (register == null)
				{
					return null;
				}
				object? module = register.Invoke(null, new object[] { ModuleId, ModuleName, ModuleCategory, ModuleDescription, true, false });
				if (module == null)
				{
					return null;
				}
				ConfigFile? config = module.GetType().GetProperty("Config", BindingFlags.Public | BindingFlags.Instance)?.GetValue(module) as ConfigFile;
				if (config == null)
				{
					return null;
				}
				_handle = new HawModuleHandle(module, config);
				return _handle;
			}
			catch
			{
				return null;
			}
		}
	}

	// Returns the shared HawModule.Config for the NativeSpectator module, or null when HawCore is absent.
	internal static ConfigFile? Open()
	{
		return OpenHandle()?.Config;
	}

	// Live HawCore master switch (HawModule.Active). False when HawCore or the module is absent.
	internal static bool IsModuleActive()
	{
		HawModuleHandle? handle = OpenHandle();
		return handle != null && handle.Active;
	}

	// True when recording/key mirroring may act: without HawCore (no shared module) the legacy
	// fallback stays open; with HawCore the live HawModule.Active master switch must be on.
	// Never writes Enabled/any config value; Active is only read.
	internal static bool IsModuleGateOpen()
	{
		HawModuleHandle? handle = OpenHandle();
		return handle == null || handle.Active;
	}

	internal static ConfigEntry<T>? BindGlobal<T>(object configFile, string section, string key, T defaultValue, string description)
	{
		MethodInfo[] methods = configFile.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance);
		for (int i = 0; i < methods.Length; i++)
		{
			MethodInfo method = methods[i];
			if (!method.Name.Equals("Bind", StringComparison.Ordinal) || !method.IsGenericMethodDefinition)
			{
				continue;
			}
			ParameterInfo[] parameters = method.GetParameters();
			if (parameters.Length != 4 || parameters[0].ParameterType != typeof(string) || parameters[1].ParameterType != typeof(string) || !parameters[2].ParameterType.IsGenericParameter)
			{
				continue;
			}
			object? result = method.MakeGenericMethod(typeof(T)).Invoke(configFile, new object[] { section, key, defaultValue, description });
			return result as ConfigEntry<T>;
		}
		return null;
	}

	// The shared per-user HawCore root; null when HawCore is not loaded.
	internal static string? Root()
	{
		try
		{
			Type? settings = FindLoadedHawSettings();
			return settings?.GetProperty("Root", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as string;
		}
		catch
		{
			return null;
		}
	}
}

// Reflection wrapper around one HawModule. Only read-only properties are touched: Enabled would
// persist to the user's module cfg, so it is never written; Active is the running master switch.
internal sealed class HawModuleHandle
{
	private readonly object _module;

	private readonly PropertyInfo? _active;

	internal HawModuleHandle(object module, ConfigFile config)
	{
		_module = module;
		Config = config;
		_active = module.GetType().GetProperty("Active", BindingFlags.Public | BindingFlags.Instance);
	}

	internal ConfigFile Config { get; }

	internal bool Active
	{
		get
		{
			if (_active == null)
			{
				return true; // Older HawCore without Active: never gate recording/mirror.
			}
			try
			{
				object? value = _active.GetValue(_module);
				return value is bool active && active;
			}
			catch
			{
				return true;
			}
		}
	}
}

internal sealed class ConfigMirrorStore : IKeyMirrorStore
{
	private readonly ConfigFile _config;

	internal ConfigMirrorStore(ConfigFile config)
	{
		_config = config;
	}

	internal ConfigFile Config => _config;

	public IKeyMirrorEntry Bind(string key, string defaultValue, string description)
	{
		ConfigEntry<string> entry = _config.Bind(KeyBindMirror.Section, key, defaultValue, description);
		return new ConfigMirrorEntry(entry);
	}

	public void Save()
	{
		_config.Save();
	}

	private sealed class ConfigMirrorEntry : IKeyMirrorEntry
	{
		private readonly ConfigEntry<string> _entry;

		internal ConfigMirrorEntry(ConfigEntry<string> entry)
		{
			_entry = entry;
		}

		public string Value
		{
			get
			{
				return _entry.Value;
			}
			set
			{
				_entry.Value = value;
			}
		}

		public void SetChangedHandler(Action changed)
		{
			_entry.SettingChanged += delegate
			{
				changed();
			};
		}
	}
}
