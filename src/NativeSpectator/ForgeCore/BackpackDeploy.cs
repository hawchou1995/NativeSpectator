using Player;

namespace ForgeCore;

public sealed class BackpackDeploy
{
	public PlayerBackpack Backpack { get; }

	public InventorySlot Slot { get; }

	public bool Mode { get; }

	public bool Skipped { get; private set; }

	public BackpackDeploy(PlayerBackpack backpack, InventorySlot slot, bool mode)
	{
		Backpack = backpack;
		Slot = slot;
		Mode = mode;
	}

	public void Skip()
	{
		Skipped = true;
	}
}
