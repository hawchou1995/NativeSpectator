using System;

namespace ForgeCore;

public sealed class WieldedSlotGate
{
	private readonly string _module;

	private readonly Type _patches;

	private Func<PlayerInventoryBase, bool>[] _releases = Array.Empty<Func<PlayerInventoryBase, bool>>();

	internal WieldedSlotGate(string module, Type patches)
	{
		_module = module;
		_patches = patches;
	}

	public IDisposable Release(Func<PlayerInventoryBase, bool> release)
	{
		Func<PlayerInventoryBase, bool> release2 = release;
		if (release2 == null)
		{
			throw new ArgumentNullException("release");
		}
		Patches.Ensure(_module, _patches);
		Func<PlayerInventoryBase, bool>[] releases = _releases;
		int num = 0;
		Func<PlayerInventoryBase, bool>[] array = new Func<PlayerInventoryBase, bool>[1 + releases.Length];
		Func<PlayerInventoryBase, bool>[] array2 = releases;
		foreach (Func<PlayerInventoryBase, bool> func in array2)
		{
			array[num] = func;
			num++;
		}
		array[num] = release2;
		num++;
		_releases = array;
		return new Subscription(delegate
		{
			_releases = Array.FindAll(_releases, (Func<PlayerInventoryBase, bool> other) => (object)other != release2);
		});
	}

	internal bool Released(PlayerInventoryBase inventory)
	{
		Func<PlayerInventoryBase, bool>[] releases = _releases;
		foreach (Func<PlayerInventoryBase, bool> func in releases)
		{
			try
			{
				if (func(inventory))
				{
					return true;
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-wielded-slot-blocked-hook-handler-failed", "A " + _module + " handler failed: " + ex);
			}
		}
		return false;
	}
}
