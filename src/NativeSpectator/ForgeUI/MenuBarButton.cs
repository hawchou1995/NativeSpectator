using System;

namespace ForgeUI;

public sealed class MenuBarButton
{
	private UIText _title;

	public string Id { get; }

	public UIText Title
	{
		get
		{
			return _title;
		}
		set
		{
			if (_title != value)
			{
				_title = value ?? UIText.Empty;
				MenuBar.Changed();
			}
		}
	}

	internal string ShownTitle => _title.In(Mod.Texts);

	public UIText? Tooltip { get; set; }

	internal string? ShownTooltip => Tooltip?.In(Mod.Texts);

	internal UIKitMod Mod { get; }

	internal Action? OnClick { get; }

	internal Action<MenuBarPage>? Build { get; }

	internal Action<MenuScreen>? BuildScreen { get; }

	internal MenuBarButton(string id, UIKitMod mod, UIText title, Action? onClick, Action<MenuBarPage>? build, Action<MenuScreen>? buildScreen)
	{
		Id = id;
		Mod = mod;
		_title = title;
		OnClick = onClick;
		Build = build;
		BuildScreen = buildScreen;
	}

	public bool Open()
	{
		if (BuildScreen == null)
		{
			return MenuBar.OpenNow(this);
		}
		return MenuScreens.Open(this);
	}

	public void Remove()
	{
		MenuBar.Remove(this);
	}
}
