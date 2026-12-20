using System;
using ForgeCore;

namespace ForgeUI;

internal static class ConfirmDialogs
{
	internal static readonly ConfirmQueue<ConfirmQuestion> Queue = new ConfirmQueue<ConfirmQuestion>(Answered);

	private static KeyAction? _yes;

	private static KeyAction? _no;

	private static ConfirmView? _view;

	private static bool _keysTried;

	internal static bool InLevel => GameEventSources.InLevel;

	internal static string YesKey => _yes?.Name ?? "";

	internal static string NoKey => _no?.Name ?? "";

	private static void Answered(ConfirmQuestion question, ConfirmAnswer answer)
	{
		try
		{
			question.Answered(answer);
		}
		catch (Exception ex)
		{
			Plugin.Error("ui-confirmation-callback-failed", "Confirmation callback of '" + question.Mod.Id + "' failed: " + ex);
		}
	}

	internal static ConfirmTicket Ask(UIKitMod mod, ConfirmQuestion question)
	{
		Prepare();
		return new ConfirmTicket(Queue.Ask(mod.Id, question));
	}

	internal static void RegisterKeys()
	{
		if (!_keysTried)
		{
			_keysTried = true;
			MenuBar.PopupsHidden += ConfirmWindow.BarHidPopups;
			_yes = UIKit.Kit.AddKeyAction("Confirm", "keys.confirm", "keys.group", "Y", KeyMode.Press, "confirm");
			_no = UIKit.Kit.AddKeyAction("Cancel", "keys.cancel", "keys.group", "N", KeyMode.Press, "confirm");
		}
	}

	private static void Prepare()
	{
		RegisterKeys();
		if (_view == null)
		{
			_view = Hud.Add(ModIds.Join("HawChow.NativeSpectator.Core", "Confirm"), new ConfirmView(), new HudSlot(HudRegion.World));
		}
	}

	internal static void Update()
	{
		if (!Queue.Showing)
		{
			ConfirmWindow.Close();
			return;
		}
		bool inLevel = InLevel;
		if (inLevel)
		{
			ConfirmWindow.Close();
		}
		else
		{
			ConfirmWindow.Follow();
		}
		bool num;
		if (!inLevel)
		{
			num = ConfirmWindow.Open;
		}
		else
		{
			if (!ConfirmView.Drawn)
			{
				return;
			}
			num = !HudFocus.Away;
		}
		if (num)
		{
			if (_yes != null && _yes.Pressed)
			{
				Queue.Answer(ConfirmAnswer.Confirm);
			}
			else if (_no != null && _no.Pressed)
			{
				Queue.Answer(ConfirmAnswer.Cancel);
			}
		}
	}
}
