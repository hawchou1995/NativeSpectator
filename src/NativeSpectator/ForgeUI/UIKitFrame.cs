using System;
using ForgeCore;

namespace ForgeUI;

internal static class UIKitFrame
{
	private static bool _playing;

	internal static bool InPlay()
	{
		if (GameEventSources.InLevel)
		{
			return Frame.Focus == eFocusState.FPS;
		}
		return false;
	}

	internal static void Update()
	{
		Language.Update();
		KeyBinds.Update();
		SettingsPages.Update();
		Input.PruneDestroyed();
		bool num = InPlay();
		if (!num)
		{
			LobbyButtons.Update();
			MenuBar.Update();
		}
		else if (!_playing)
		{
			MenuBar.Hidden();
		}
		_playing = num;
		ConfirmDialogs.Update();
		HudFocus.Update();
		Hud.Update();
		if (PatchGroups.Has(PatchGroup.Objectives))
		{
			UIKit.ObjectivesReading.Tick();
		}
		Picker.Tick();
	}

	internal static void LateUpdate()
	{
		Picker.Pin();
		GameHud.LateUpdate();
		CrosshairAttachments.LateUpdate();
		try
		{
			GearIcons.Update();
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-gear-icon-update-failed", "Gear icon update failed: " + ex);
		}
		try
		{
			ScreenStack.Tick();
		}
		catch (Exception ex2)
		{
			Plugin.Error("ui-screen-effect-stack-update-failed", "Screen effect stack update failed: " + ex2);
		}
	}
}
