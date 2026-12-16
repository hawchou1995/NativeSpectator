using ForgeCore;

namespace ForgeUI;

internal static class HudFocus
{
	internal static bool Away { get; private set; }

	internal static void Update()
	{
		Track();
		HudPointer.Update();
	}

	private static void Track()
	{
		bool flag = GameEventSources.InLevel && IsAway(Frame.Focus);
		if (flag != Away)
		{
			Away = flag;
			ScreenLayer.Refresh();
		}
	}

	private static bool IsAway(eFocusState focus)
	{
		switch (focus)
		{
		case eFocusState.MainMenu:
		case eFocusState.DebugMenu:
		case eFocusState.ComputerTerminal:
		case eFocusState.Map:
		case eFocusState.Console:
		case eFocusState.GlobalPopupMessage:
			return true;
		default:
			return false;
		}
	}
}
