namespace ForgeCore;

public sealed class ItemSpawn
{
	public uint Id { get; }

	public ItemMode Mode { get; }

	public Item? Item { get; internal set; }

	public ItemSpawn(uint id, ItemMode mode)
	{
		Id = id;
		Mode = mode;
	}
}
