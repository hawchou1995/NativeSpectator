using System;
using System.Linq;
using BepInEx.Configuration;
using ForgeCore;
using ForgeUI;

namespace ForgeAudio;

internal static class Plugin
{
	internal const string Id = "HawChow.NativeSpectator.Core";

	internal const string Channel = "NAinfini.ForgeAudio";

	private static readonly ModLog Logger = Log.For("HawChow.NativeSpectator.Core");

	private static ConfigEntry<float>? _master;

	private static readonly ConfigEntry<float>?[] Volumes = new ConfigEntry<float>[9];

	private static ConfigFile? _config;

	private static readonly LazyGroups<HookGroup> Groups = Patches.Groups("HawChow.NativeSpectator.Core", delegate(Type type)
	{
		object[] customAttributes = type.GetCustomAttributes(typeof(LazyHookAttribute), inherit: false);
		return (customAttributes == null || customAttributes.Length <= 0) ? null : new HookGroup?(((LazyHookAttribute)customAttributes[0]).Group);
	}, delegate(HookGroup group, Type type, Exception e)
	{
		switch (group)
		{
		case HookGroup.Body:
			BodySounds.Disable("the game's feedback player could not be hooked: " + e);
			break;
		case HookGroup.Reserved:
			ReservedEvents.Disable("the hook " + type.Name + " could not be put on the game: " + e);
			break;
		default:
			Logger.Error("The " + group.ToString() + " hook " + type.Name + " could not be put on the game: " + e);
			break;
		}
	});

	internal static ConfigEntry<float>? MasterVolume => _master;

	internal static void ReadVolumes()
	{
		GameContext.KitMaster = _master?.Value ?? 1f;
		for (int i = 0; i < 9; i++)
		{
			GameContext.KitVolume[i] = Volumes[i]?.Value ?? 1f;
		}
	}

	internal static void InstallHooks(HookGroup group)
	{
		if (!Groups.Has(group))
		{
			if (group == HookGroup.Weapon)
			{
				WeaponActions.Subscribe();
			}
			Groups.Ensure(group);
		}
	}

	internal static ConfigEntry<float>? CategoryVolume(int category)
	{
		return Volumes[category];
	}

	internal static void SetVolume(ConfigEntry<float>? entry, float value)
	{
		if (entry == null || _config == null)
		{
			return;
		}
		bool saveOnConfigSet = _config.SaveOnConfigSet;
		_config.SaveOnConfigSet = false;
		try
		{
			entry.Value = Math.Clamp(value, 0f, 1f);
		}
		finally
		{
			_config.SaveOnConfigSet = saveOnConfigSet;
		}
	}

	internal static void SaveVolumes()
	{
		try
		{
			_config?.Save();
		}
		catch (Exception ex)
		{
			Logger.Error("The kit's volumes could not be saved to HawChow.NativeSpectator.Core.cfg: " + ex);
		}
	}

	internal static void Error(string message)
	{
		Logger.Error(message);
	}

	internal static void Load()
	{
		_config = Settings.For("HawChow.NativeSpectator.Core");
		Settings.Batch("HawChow.NativeSpectator.Core", delegate(ConfigFile file)
		{
			_master = file.Bind("Volume", "Master", 1f, new ConfigDescription("Every sound played through ForgeAudio, by every mod, on top of the game's own volume sliders.", new AcceptableValueRange<float>(0f, 1f)));
			for (int j = 0; j < 9; j++)
			{
				Volumes[j] = file.Bind("Volume", AudioCategories.Names[j], 1f, new ConfigDescription("Every mod's " + AudioCategories.Meanings[j] + ".", new AcceptableValueRange<float>(0f, 1f)));
			}
		});
		ReadVolumes();
		_master.SettingChanged += delegate
		{
			ReadVolumes();
		};
		ConfigEntry<float>[] volumes = Volumes;
		for (int i = 0; i < volumes.Length; i++)
		{
			volumes[i].SettingChanged += delegate
			{
				ReadVolumes();
			};
		}
		SettingsPages.AddAudioSliders("ForgeAudio.volumes", "volume.heading", AudioVolumes.Controls.Select((VolumeControl c) => new SettingsSlider(c.Id, c.TextKey, c.Get, c.Set)).ToList(), AudioVolumes.ResetAll);
		GameContext.Subscribe();
		AudioKit.SubscribeGameSounds();
		AudioLog.Sink = delegate(string key, AudioFailure failure)
		{
			if (failure.Code != AudioError.DeviceChanged && Logger.FirstReport(key))
			{
				Logger.Error(failure.ToString());
			}
		};
		AudioKit.MainThread = Environment.CurrentManagedThreadId;
		ClipUpload.Initialize();
		AudioDriver.Start();
		SyncPlays.Open();
		AudioKit.Ready = true;
	}
}
