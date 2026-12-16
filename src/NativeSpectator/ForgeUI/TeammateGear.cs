using UnityEngine;

namespace ForgeUI;

public readonly struct TeammateGear
{
	public TeammateItem Primary { get; }

	public TeammateItem Special { get; }

	public TeammateItem Tool { get; }

	public ResourcePackKind Pack { get; }

	public int PackUses { get; }

	public Sprite? Consumable { get; }

	public int Consumables { get; }

	internal TeammateGear(TeammateItem primary, TeammateItem special, TeammateItem tool, ResourcePackKind pack, int packUses, Sprite? consumable, int consumables)
	{
		Primary = primary;
		Special = special;
		Tool = tool;
		Pack = pack;
		PackUses = packUses;
		Consumable = consumable;
		Consumables = consumables;
	}
}
