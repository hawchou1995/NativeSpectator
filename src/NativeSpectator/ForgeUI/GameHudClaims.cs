using System;
using System.Collections.Generic;

namespace ForgeUI;

public sealed class GameHudClaims
{
	internal sealed class Claim
	{
		public string Id { get; }

		public bool IsChatMove { get; }

		public int Priority { get; }

		public bool Active { get; internal set; }

		public GameHudPart Hides { get; internal set; }

		public GameHudPart Keep => GameHudPart.All & ~Hides;

		internal Claim(string id, bool chat, int priority)
		{
			Id = id;
			IsChatMove = chat;
			Priority = priority;
		}
	}

	public const GameHudPart DefaultKeep = GameHudPart.NavMarkers | GameHudPart.Chat | GameHudPart.CrosshairFeedback | GameHudPart.GlassCurve;

	private readonly List<Claim> _claims = new List<Claim>();

	public GameHudPart Hidden
	{
		get
		{
			GameHudPart gameHudPart = GameHudPart.None;
			for (int i = 0; i < _claims.Count; i++)
			{
				Claim claim = _claims[i];
				if (claim.Active && !claim.IsChatMove)
				{
					gameHudPart |= claim.Hides;
				}
			}
			return gameHudPart;
		}
	}

	internal Claim? ChatWinner
	{
		get
		{
			Claim claim = null;
			for (int i = 0; i < _claims.Count; i++)
			{
				Claim claim2 = _claims[i];
				if (claim2.Active && claim2.IsChatMove && (claim == null || claim2.Priority > claim.Priority || (claim2.Priority == claim.Priority && string.CompareOrdinal(claim2.Id, claim.Id) < 0)))
				{
					claim = claim2;
				}
			}
			return claim;
		}
	}

	public bool AnyActive
	{
		get
		{
			for (int i = 0; i < _claims.Count; i++)
			{
				if (_claims[i].Active)
				{
					return true;
				}
			}
			return false;
		}
	}

	internal Claim AddHide(string id, GameHudPart keep)
	{
		Claim claim = new Claim(id, chat: false, 0)
		{
			Hides = (GameHudPart.All & ~keep)
		};
		_claims.Add(claim);
		return claim;
	}

	internal Claim AddHideOnly(string id, GameHudPart parts)
	{
		Claim claim = new Claim(id, chat: false, 0)
		{
			Hides = (parts & GameHudPart.All)
		};
		_claims.Add(claim);
		return claim;
	}

	internal Claim AddChatMove(string id, int priority)
	{
		Claim claim = new Claim(id, chat: true, priority);
		_claims.Add(claim);
		return claim;
	}

	internal void Remove(Claim claim)
	{
		_claims.Remove(claim);
	}

	internal void SetActive(Claim claim, bool active)
	{
		claim.Active = active;
	}

	internal void SetKeep(Claim claim, GameHudPart keep)
	{
		claim.Hides = GameHudPart.All & ~keep;
	}

	internal void SetHides(Claim claim, GameHudPart parts)
	{
		claim.Hides = parts & GameHudPart.All;
	}

	internal void ReleaseAll(Action<Claim> released)
	{
		for (int i = 0; i < _claims.Count; i++)
		{
			Claim claim = _claims[i];
			if (claim.Active)
			{
				claim.Active = false;
				released(claim);
			}
		}
	}
}
