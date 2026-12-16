using System;

namespace ForgeAudio;

public sealed class WeaponActionClaim : IDisposable
{
	internal readonly Action<WeaponAction> Handler;

	internal ClaimBook<WeaponActionClaim>.Entry? Entry;

	internal bool HandlerFailed;

	public string ModId { get; }

	public Item Weapon { get; }

	public WeaponAction Kinds { get; }

	public int Priority { get; }

	public bool Active => Entry?.Live ?? false;

	internal WeaponActionClaim(string modId, Item weapon, WeaponAction kinds, int priority, Action<WeaponAction> handler)
	{
		ModId = modId;
		Weapon = weapon;
		Kinds = kinds;
		Priority = priority;
		Handler = handler;
	}

	public void Dispose()
	{
		if (Entry != null)
		{
			WeaponActions.Book.Remove(Entry);
		}
	}
}
