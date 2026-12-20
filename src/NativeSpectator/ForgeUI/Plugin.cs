using System;
using BepInEx;
using ForgeCore;

namespace ForgeUI;

internal static class Plugin
{
	internal const string Id = "HawChow.NativeSpectator.Core";

	internal static readonly ModLog Logger = Log.For("HawChow.NativeSpectator.Core");

	internal static Action<string> Notice { get; set; } = delegate
	{
	};

	internal static bool VisorEnabled { get; private set; } = true;

	internal static float VisorFrame { get; private set; } = 0.13f;

	internal static float CrackMax { get; private set; } = 0.3f;

	internal static float HitFlashPeak { get; private set; } = 0.35f;

	internal static float HitFlashSeconds { get; private set; } = 0.3f;

	internal static float Glow { get; private set; } = 1f;

	internal static bool Fringe { get; private set; } = true;

	internal static float OffsetX { get; private set; }

	internal static float OffsetY { get; private set; }

	internal static float HudOffsetX { get; private set; }

	internal static float HudOffsetY { get; private set; }

	internal static float HudSafeMargin { get; private set; } = 48f;

	private static void Watch<T>(string section, string key, T value, string description, Action<T> set)
	{
		set(Settings.Bind("HawChow.NativeSpectator.Core", section, key, value, description, set).Value);
	}

	private static void Offset(string section, string key, float value, string description, Action<float> set)
	{
		string section2 = section;
		string key2 = key;
		Action<float> set2 = set;
		Watch(section2, key2, value, description, delegate(float v)
		{
			if (!float.IsFinite(v))
			{
				Error("ui-must-be-finite-using-0-instead", section2 + " / " + key2 + " must be finite; using 0 instead.");
				v = 0f;
			}
			set2(v);
		});
	}

	private static void Strength(string key, float value, string description, Action<float> set, float max)
	{
		Action<float> set2 = set;
		Watch("Screen", key, value, description, delegate(float v)
		{
			set2(Math.Clamp(float.IsFinite(v) ? v : value, 0f, max));
		});
	}

	internal static void Error(string code, string detail)
	{
		Logger.ErrorOnce(code, detail);
	}

	internal static void Load()
	{
		Offset("Lobby", "ButtonOffsetX", 0f, "Moves every lobby button added by mods right (positive) or left, in menu units (about pixels at 1080p). Use it when another mod draws over them.", delegate(float v)
		{
			OffsetX = v;
		});
		Offset("Lobby", "ButtonOffsetY", 0f, "Moves every lobby button added by mods up (positive) or down, in menu units (about pixels at 1080p).", delegate(float v)
		{
			OffsetY = v;
		});
		Offset("Hud", "OffsetX", 0f, "Moves every in-level HUD element added by mods right (positive) or left, in HUD units (about pixels at 1080p).", delegate(float v)
		{
			HudOffsetX = v;
		});
		Offset("Hud", "OffsetY", 0f, "Moves every in-level HUD element added by mods up (positive) or down, in HUD units (about pixels at 1080p).", delegate(float v)
		{
			HudOffsetY = v;
		});
		Offset("Hud", "SafeMargin", 48f, "How far HUD elements that sit on a screen corner or edge stay from the screen edge, in HUD units (about pixels at 1080p). Raise it on a TV that crops the picture.", delegate(float v)
		{
			HudSafeMargin = Math.Max(0f, v);
		});
		Language.Bind();
		GameEvents.LevelEnded += GameHud.LevelEnded;
		GameEvents.LevelEnded += LocalHits.LevelEnded;
		GameEvents.LevelEnded += ScreenStack.LevelEnded;
		GameEvents.CheckpointReloaded += EnemyHealthBars.Clear;
		KeyBinds.Load(Paths.ConfigPath);
		Watch("Screen", "Visor", value: true, "Draws the helmet visor overlay some mods show (its frame, shade, cracks and heat glow). Turn it off for a clear screen.", delegate(bool v)
		{
			VisorEnabled = v;
		});
		Strength("VisorFrame", 0.13f, "Opacity of the visor's frame lines, 0 to 1.", delegate(float v)
		{
			VisorFrame = v;
		}, 1f);
		Strength("CracksMax", 0.3f, "Highest opacity of visor cracks, 0 to 1 (they keep clear of the middle of the screen).", delegate(float v)
		{
			CrackMax = v;
		}, 1f);
		Strength("HitFlashPeak", 0.35f, "Peak opacity of the hit-direction flash on the screen edge, 0 to 1.", delegate(float v)
		{
			HitFlashPeak = v;
		}, 1f);
		Strength("Glow", 1f, "Multiplies the soft glow round HUD pieces mods draw, 0 to 2; 0 turns it off.", delegate(float v)
		{
			Glow = v;
		}, 2f);
		Watch("Screen", "Fringe", value: true, "Draws a faint 1 px red and blue colour fringe on HUD pieces mods draw, like a display seen through a visor. Turn it off for clean edges.", delegate(bool v)
		{
			Fringe = v;
		});
		Strength("HitFlashSeconds", 0.3f, "How long a full hit-direction flash lasts, 0.1 to 2 seconds.", delegate(float v)
		{
			HitFlashSeconds = Math.Max(0.1f, v);
		}, 2f);
		PatchGroups.Ensure(PatchGroup.GearIcons);
		ConfirmDialogs.RegisterKeys();
	}
}
