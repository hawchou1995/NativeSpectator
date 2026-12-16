using System;

namespace ForgeUI;

internal sealed class ConfirmQuestion
{
	internal readonly UIKitMod Mod;

	internal readonly UIText Title;

	internal readonly UIText Body;

	internal readonly UIText? Yes;

	internal readonly UIText? No;

	internal readonly Action<ConfirmAnswer> Answered;

	internal string TitleText => Title.In(Mod.Texts);

	internal string BodyText => Body.In(Mod.Texts);

	internal string YesText
	{
		get
		{
			if (Yes == null)
			{
				return UIKit.Kit.Text("confirm.yes");
			}
			return Yes.In(Mod.Texts);
		}
	}

	internal string NoText
	{
		get
		{
			if (No == null)
			{
				return UIKit.Kit.Text("confirm.no");
			}
			return No.In(Mod.Texts);
		}
	}

	internal ConfirmQuestion(UIKitMod mod, UIText title, UIText body, Action<ConfirmAnswer> answered, UIText? confirm, UIText? cancel)
	{
		Mod = mod;
		Title = title;
		Body = body;
		Answered = answered;
		Yes = confirm;
		No = cancel;
	}
}
