using System;
using CellMenu;

namespace ForgeUI;

public sealed class LobbyButton
{
	private UIText _title;

	internal int NoteFrame = -1;

	internal string? NoteValue;

	public string Id { get; }

	public LobbyArea Area { get; }

	public LobbyWidth Width { get; }

	public UIText Title
	{
		get
		{
			return _title;
		}
		set
		{
			_title = value ?? UIText.Empty;
		}
	}

	internal string ShownTitle => _title.In(Mod.Texts);

	public UIText? Tooltip { get; set; }

	internal string? ShownTooltip => Tooltip?.In(Mod.Texts);

	public bool WithoutApparel { get; set; }

	internal UIKitMod Mod { get; }

	internal Action<CM_PlayerLobbyBar> OnClick { get; }

	internal Func<string>? Note { get; }

	internal Func<CM_PlayerLobbyBar, bool>? Visible { get; }

	internal LobbyButton(string id, UIKitMod mod, LobbyArea area, LobbyWidth width, UIText title, Action<CM_PlayerLobbyBar> onClick, Func<string>? note, Func<CM_PlayerLobbyBar, bool>? visible)
	{
		Id = id;
		Mod = mod;
		Area = area;
		Width = width;
		_title = title;
		OnClick = onClick;
		Note = note;
		Visible = visible;
	}

	public void Remove()
	{
		LobbyButtons.Remove(this);
	}
}
