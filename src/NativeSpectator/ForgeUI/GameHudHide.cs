using System;

namespace ForgeUI;

public sealed class GameHudHide
{
	internal GameHudClaims.Claim Claim { get; }

	public string Id { get; }

	public static bool CanHold
	{
		get
		{
			string why;
			return GameHud.CanHold(out why);
		}
	}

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
					Plugin.Error("ui-game-hud-claim-not-taken", "Game HUD claim '" + Id + "' not taken: " + why + ".");
				}
				else
				{
					GameHud.Claims.SetActive(Claim, value);
				}
			}
		}
	}

	public GameHudPart Hides
	{
		get
		{
			return Claim.Hides;
		}
		set
		{
			GameHud.Claims.SetHides(Claim, value);
		}
	}

	public GameHudPart Keep
	{
		get
		{
			return Claim.Keep;
		}
		set
		{
			GameHud.Claims.SetKeep(Claim, value);
		}
	}

	public event Action<GameHudRelease>? Released;

	internal GameHudHide(string id, GameHudClaims.Claim claim)
	{
		Id = id;
		Claim = claim;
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
	}
}
