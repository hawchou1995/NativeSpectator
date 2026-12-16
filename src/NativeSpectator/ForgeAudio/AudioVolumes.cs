using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ForgeCore;
using UnityEngine;

namespace ForgeAudio;

public static class AudioVolumes
{
	private const float SaveDelay = 0.5f;

	public const string KeyPrefix = "volume.";

	private static float _saveAt = -1f;

	public const string HeadingKey = "volume.heading";

	public static IReadOnlyList<VolumeControl> Controls { get; } = BuildControls();

	public static float Master
	{
		get
		{
			return Plugin.MasterVolume?.Value ?? 1f;
		}
		set
		{
			Write(Plugin.MasterVolume, value);
		}
	}

	public static float Get(string category)
	{
		return Entry(category)?.Value ?? 1f;
	}

	public static void Set(string category, float value)
	{
		Write(Entry(category), value);
	}

	public static void ResetAll()
	{
		Plugin.SetVolume(Plugin.MasterVolume, 1f);
		for (int i = 0; i < 9; i++)
		{
			Plugin.SetVolume(Plugin.CategoryVolume(i), 1f);
		}
		_saveAt = -1f;
		Plugin.SaveVolumes();
	}

	internal static void Tick()
	{
		if (!(_saveAt < 0f) && !(Frame.UnscaledTime < _saveAt))
		{
			_saveAt = -1f;
			Plugin.SaveVolumes();
		}
	}

	private static void Write(ConfigEntry<float>? entry, float value)
	{
		Plugin.SetVolume(entry, value);
		_saveAt = Time.unscaledTime + 0.5f;
	}

	private static ConfigEntry<float>? Entry(string category)
	{
		int num = Array.IndexOf(AudioCategories.Names, category);
		if (num < 0)
		{
			throw new ArgumentException("Unknown category '" + category + "'; the categories are " + AudioCategories.Known + ".", "category");
		}
		return Plugin.CategoryVolume(num);
	}

	private static VolumeControl[] BuildControls()
	{
		VolumeControl[] array = new VolumeControl[10]
		{
			new VolumeControl("master", () => Master, delegate(float value)
			{
				Master = value;
			}),
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null
		};
		for (int i = 0; i < 9; i++)
		{
			string name = AudioCategories.Names[i];
			array[i + 1] = new VolumeControl(name, () => Get(name), delegate(float value)
			{
				Set(name, value);
			});
		}
		return array;
	}
}
