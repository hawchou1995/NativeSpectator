using System;
using Player;

namespace ForgeCore;

public sealed class LocalItemGate
{
	private readonly string _module;

	private readonly Type _patches;

	private Func<InventorySlot, bool>[] _hides = Array.Empty<Func<InventorySlot, bool>>();

	internal LocalItemGate(string module, Type patches)
	{
		_module = module;
		_patches = patches;
	}

	public IDisposable Hide(Func<InventorySlot, bool> hide)
	{
		Func<InventorySlot, bool> hide2 = hide;
		if (hide2 == null)
		{
			throw new ArgumentNullException("hide");
		}
		Patches.Ensure(_module, _patches);
		Func<InventorySlot, bool>[] hides = _hides;
		int num = 0;
		Func<InventorySlot, bool>[] array = new Func<InventorySlot, bool>[1 + hides.Length];
		Func<InventorySlot, bool>[] array2 = hides;
		foreach (Func<InventorySlot, bool> func in array2)
		{
			array[num] = func;
			num++;
		}
		array[num] = hide2;
		num++;
		_hides = array;
		return new Subscription(delegate
		{
			_hides = Array.FindAll(_hides, (Func<InventorySlot, bool> other) => (object)other != hide2);
		});
	}

	internal bool Hidden(InventorySlot slot)
	{
		Func<InventorySlot, bool>[] hides = _hides;
		foreach (Func<InventorySlot, bool> func in hides)
		{
			try
			{
				if (func(slot))
				{
					return true;
				}
			}
			catch (Exception ex)
			{
				Plugin.Logger.ErrorOnce("core-local-item-held-hook-handler-failed", "A " + _module + " handler failed: " + ex);
			}
		}
		return false;
	}
}
