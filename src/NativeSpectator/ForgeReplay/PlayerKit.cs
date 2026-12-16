using System;

namespace ForgeReplay;

internal readonly record struct PlayerKit(bool Known, uint PackItem, int PackCount, uint ConsumableItem, int ConsumableCount, uint CarryItem, bool Flashlight, uint[] Pockets)
{
	internal static PlayerKit Read(PayloadReader read)
	{
		uint packItem = (uint)read.U();
		int packCount = (int)read.U();
		uint consumableItem = (uint)read.U();
		int consumableCount = (int)read.U();
		uint carryItem = (uint)read.U();
		bool flashlight = read.U() == 1;
		uint[] array = new uint[Math.Min((int)read.U(), 64)];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = (uint)read.U();
		}
		return new PlayerKit(Known: true, packItem, packCount, consumableItem, consumableCount, carryItem, flashlight, array);
	}
}
