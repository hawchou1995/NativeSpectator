using System;
using ForgeCore;

namespace ForgeUI;

internal static class GameHudSettings
{
	private static readonly eCellSettingID?[] Shows = new eCellSettingID?[5]
	{
		eCellSettingID.HUD_PUI_Inventory_Show,
		eCellSettingID.HUD_PUI_Statusbar_Show,
		eCellSettingID.HUD_PUI_WObjective_Show,
		null,
		eCellSettingID.HUD_PUI_Subtitles_Show
	};

	private static readonly eCellSettingID[] Scales = new eCellSettingID[5]
	{
		eCellSettingID.HUD_PUI_Inventory_Scale,
		eCellSettingID.HUD_PUI_Statusbar_Scale,
		eCellSettingID.HUD_PUI_WObjective_Scale,
		eCellSettingID.HUD_PUI_WIntel_Scale,
		eCellSettingID.HUD_PUI_Subtitles_Scale
	};

	private static readonly bool[] Shown = new bool[5] { true, true, true, true, true };

	private static readonly float[] Scaled = new float[5] { 1f, 1f, 1f, 1f, 1f };

	private static bool _dirty = true;

	private static bool _away;

	private static bool _subscribed;

	private static bool _noticed;

	private static bool _failed;

	internal static bool Show(HudPart part)
	{
		Read();
		return Shown[(uint)part];
	}

	internal static float Scale(HudPart part)
	{
		Read();
		return Scaled[(uint)part];
	}

	private static void Read()
	{
		if (!_subscribed)
		{
			_subscribed = true;
			GameEvents.StateChanged += delegate
			{
				_dirty = true;
			};
		}
		bool away = HudFocus.Away;
		if (_away && !away)
		{
			_dirty = true;
		}
		_away = away;
		if (!_dirty || _failed)
		{
			return;
		}
		_dirty = false;
		try
		{
			for (int i = 0; i < Shows.Length; i++)
			{
				eCellSettingID? eCellSettingID = Shows[i];
				if (eCellSettingID.HasValue)
				{
					eCellSettingID valueOrDefault = eCellSettingID.GetValueOrDefault();
					Shown[i] = CellSettingsManager.GetBoolValue(valueOrDefault);
				}
				float floatValue = CellSettingsManager.GetFloatValue(Scales[i]);
				Scaled[i] = ((float.IsFinite(floatValue) && floatValue > 0f) ? MathF.Round(floatValue, 2) : 1f);
			}
			if (!_noticed)
			{
				_noticed = true;
				Plugin.Notice("HUD looks follow the game's show and scale settings of the inventory, status bar, objective, intel and subtitles; the game lays them over the scene with its HUD opacity (" + Log.Num(CellSettingsManager.GetFloatValue(global::eCellSettingID.HUD_Player_Opacity)) + "), skewing (" + Log.Num(CellSettingsManager.GetFloatValue(global::eCellSettingID.HUD_Player_Skewing)) + ") and pixel effects (" + Log.Num(CellSettingsManager.GetFloatValue(global::eCellSettingID.HUD_Player_PixelEffects)) + "), as its own HUD; the looks do not compensate for them.");
			}
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-hud-game-settings-unreadable", "The game's HUD settings could not be read; the looks draw every part at full scale: " + ex);
			_failed = true;
		}
	}
}
