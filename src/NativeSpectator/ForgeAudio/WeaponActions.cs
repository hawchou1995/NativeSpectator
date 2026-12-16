using System;
using ForgeCore;
using Gear;

namespace ForgeAudio;

internal static class WeaponActions
{
	internal static readonly ClaimBook<WeaponActionClaim> Book = new ClaimBook<WeaponActionClaim>();

	private const WeaponAction AllKinds = WeaponAction.ReloadStart | WeaponAction.ReloadDone | WeaponAction.DryFire;

	internal static WeaponActionClaim? Claim(string modId, Item item, WeaponAction kinds, Action<WeaponAction> handler, int priority)
	{
		string text = null;
		if (!AudioKit.ValidIdentity(modId))
		{
			text = "invalid mod ID";
		}
		else if (item == null || item.WasCollected)
		{
			text = "no weapon";
		}
		else if (kinds == (WeaponAction)0 || ((uint)kinds & 0xFFFFFFF8u) != 0)
		{
			int num = (int)kinds;
			text = "invalid kinds " + num;
		}
		else if (handler == null)
		{
			text = "no handler";
		}
		if (text != null)
		{
			AudioLog.Report(AudioError.InvalidOptions, (modId ?? "?") + ": weapon action claim refused (" + text + ").");
			return null;
		}
		if (!AudioKit.OnMainThread)
		{
			AudioLog.Report(AudioError.WrongThread, modId + ": weapon actions must be claimed on the Unity main thread.");
			return null;
		}
		Plugin.InstallHooks(HookGroup.Weapon);
		WeaponActionClaim weaponActionClaim = new WeaponActionClaim(modId, item, kinds, priority, handler);
		weaponActionClaim.Entry = Book.Add(weaponActionClaim, new IntPtr[1] { item.Pointer }, (int)kinds, priority);
		return weaponActionClaim;
	}

	internal static void Subscribe()
	{
		GameHooks.ReloadTriggered.Around((ItemEquippable item) => Book.Count != 0 && item.IsReloading, ReloadTriggered);
		GameHooks.ReloadDone.After(delegate(ItemEquippable item, bool ran)
		{
			if (ran)
			{
				Raise(item, WeaponAction.ReloadDone);
			}
		});
		GameHooks.AutoDryFired.After(delegate(BWA_Auto archetype, bool _)
		{
			Raise(archetype.m_weapon, WeaponAction.DryFire);
		});
		GameHooks.SemiDryFired.After(delegate(BWA_Semi archetype, bool _)
		{
			Raise(archetype.m_weapon, WeaponAction.DryFire);
		});
	}

	private static void ReloadTriggered(ItemEquippable item, bool wasReloading, bool ran)
	{
		if (ran && Book.Count != 0 && !wasReloading && item.IsReloading)
		{
			Raise(item, WeaponAction.ReloadStart);
		}
	}

	internal static void Clear()
	{
		Book.Clear();
	}

	internal static void Raise(Item? item, WeaponAction action)
	{
		if (Book.Count == 0 || item == null || item.WasCollected)
		{
			return;
		}
		WeaponActionClaim weaponActionClaim = Book.Find(item.Pointer, (int)action);
		if (weaponActionClaim == null)
		{
			return;
		}
		try
		{
			weaponActionClaim.Handler(action);
		}
		catch (Exception ex)
		{
			if (!weaponActionClaim.HandlerFailed)
			{
				AudioLog.Report(AudioError.CallbackFailed, weaponActionClaim.ModId + ": weapon action handler failed (" + ex?.ToString() + ").");
			}
			weaponActionClaim.HandlerFailed = true;
		}
	}
}
