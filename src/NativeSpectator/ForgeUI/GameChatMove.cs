using System;
using UnityEngine;

namespace ForgeUI;

public sealed class GameChatMove
{
	internal GameHudClaims.Claim Claim { get; }

	internal ChatSpace Space { get; }

	internal float Width { get; }

	internal int Lines { get; }

	public string Id { get; }

	public Color Accent { get; set; } = UIKitColors.Cockpit;

	public ChatLook? Look { get; set; }

	public bool Active
	{
		get
		{
			return Claim.Active;
		}
		set
		{
			if (Claim.Active != value)
			{
				if (value && !GameHud.CanHold(out string why))
				{
					Plugin.Error("ui-chat-move-not-taken", "Chat move '" + Id + "' not taken: " + why + ".");
				}
				else
				{
					GameHud.Claims.SetActive(Claim, value);
				}
			}
		}
	}

	public event Action<GameHudRelease>? Released;

	internal GameChatMove(string id, GameHudClaims.Claim claim, ChatSpace space, float width, int lines)
	{
		Id = id;
		Claim = claim;
		Space = space;
		Width = width;
		Lines = lines;
	}

	internal void OnReleased(GameHudRelease why)
	{
		this.Released?.Invoke(why);
	}

	public void Remove()
	{
		GameHud.Claims.SetActive(Claim, active: false);
		GameHud.Unregister(Id, this);
		GameHud.Claims.Remove(Claim);
		Space.Remove();
	}
}
