using UnityEngine;

namespace ForgeUI;

public readonly struct LobbyStripItem
{
	private readonly UIText? _text;

	public static LobbyStripItem Empty => new LobbyStripItem(empty: true);

	public Sprite? Icon { get; }

	public UIText Text => _text ?? UIText.Empty;

	public bool IsEmpty { get; }

	public LobbyStripItem(Sprite? icon, UIText? text = null)
	{
		Icon = icon;
		_text = text;
		IsEmpty = false;
	}

	private LobbyStripItem(bool empty)
	{
		Icon = null;
		_text = null;
		IsEmpty = empty;
	}
}
