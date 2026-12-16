using System;
using UnityEngine;

namespace ForgeAudio;

internal static class AudioDriver
{
	private static AudioSettings.AudioConfigurationChangeHandler? _deviceCallback;

	internal static void Start()
	{
		_deviceCallback = (Action<bool>)delegate
		{
			Engine.DeviceChanged = true;
		};
		AudioSettings.OnAudioConfigurationChanged += _deviceCallback;
	}

	internal static void Update()
	{
		try
		{
			GameContext.Refresh();
		}
		catch (Exception e)
		{
			StepFailed("context", e);
		}
		try
		{
			Assets.Tick();
		}
		catch (Exception e2)
		{
			StepFailed("assets", e2);
		}
		try
		{
			Engine.Tick();
		}
		catch (Exception e3)
		{
			StepFailed("engine", e3);
			Engine.Clear(EndReason.Failed);
		}
		try
		{
			Sustains.Tick();
		}
		catch (Exception e4)
		{
			StepFailed("sustains", e4);
		}
		try
		{
			AudioVolumes.Tick();
		}
		catch (Exception e5)
		{
			StepFailed("volumes", e5);
		}
	}

	private static void StepFailed(string name, Exception e)
	{
		AudioLog.Report("driver-update-" + name, AudioError.NotReady, "Audio driver update (" + name + ") failed: " + e);
	}

	internal static void Shutdown()
	{
		if (_deviceCallback != null)
		{
			AudioSettings.OnAudioConfigurationChanged -= _deviceCallback;
		}
		_deviceCallback = null;
		Engine.Clear(EndReason.PluginUnloaded);
		Sustains.Clear();
		BodySounds.Clear();
		WeaponActions.Clear();
		Assets.Clear();
		ListenerOutput.Shutdown();
		GameContext.HasListener = false;
		AudioKit.Ready = false;
	}
}
