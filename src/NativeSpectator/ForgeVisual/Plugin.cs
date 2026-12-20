using System;
using BepInEx.Configuration;
using ForgeCore;

namespace ForgeVisual;

internal static class Plugin
{
	internal const string Id = "HawChow.NativeSpectator.Core";

	internal static ModLog Logger { get; private set; } = null;

	internal static Action<string> Notice { get; set; } = delegate
	{
	};

	internal static ConfigEntry<bool> FlashLights { get; private set; } = null;

	internal static ConfigEntry<float> ShakeStrength { get; private set; } = null;

	internal static ConfigEntry<bool> Outlines { get; private set; } = null;

	internal static void Load()
	{
		Logger = Log.For("HawChow.NativeSpectator.Core");
		FlashLights = Settings.Bind("HawChow.NativeSpectator.Core", "Effects", "FlashLights", value: true, "Short point lights at blasts, hits and muzzles drawn through ForgeVisual, for every mod together. Lights held on burning or glowing things stay.");
		ShakeStrength = Settings.Bind("HawChow.NativeSpectator.Core", "Camera", "ShakeStrength", 1f, "How strongly blasts, landings and hits drawn through ForgeVisual shake your view, from 0 (off) to 1 (full), for every mod together.");
		Outlines = Settings.Bind("HawChow.NativeSpectator.Core", "Outlines", "Enabled", value: true, "Draws the outlines mods put round enemies and objects (Forge Frames' cockpit and others), including those seen through walls. Turn off to hide them in every mod.");
		ConfigEntry<bool> culling = Settings.Bind("HawChow.NativeSpectator.Core", "Culling", "Enabled", value: true, "Pauses and hides effects that are far from you or outside your view, and brings them back when you look their way. Large effects (blasts, air strikes) are drawn from any distance. Turn off to draw every effect always.");
		ConfigEntry<float> distance = Settings.Bind("HawChow.NativeSpectator.Core", "Culling", "Distance", 70f, "Metres beyond which an effect is paused and hidden (measured to its edge), 10 to 1000. A slot that names its own distance keeps it.");
		FxCulling.Enabled = culling.Value;
		FxCulling.Distance = Math.Clamp(float.IsFinite(distance.Value) ? distance.Value : 70f, 10f, 1000f);
		culling.SettingChanged += delegate
		{
			FxCulling.Enabled = culling.Value;
		};
		distance.SettingChanged += delegate
		{
			FxCulling.Distance = Math.Clamp(float.IsFinite(distance.Value) ? distance.Value : 70f, 10f, 1000f);
		};
		Scene.Subscribe();
		FirstPersonWear.SubscribeFit();
		ShaderWarm.Queue();
	}
}
