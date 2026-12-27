using System;
using System.Collections.Generic;
using HawReplayFoundation;
using GameData;
using Gear;

namespace ForgeReplay;

internal static class AmmoCaps
{
	private static readonly Dictionary<(string, int), uint> Known = new Dictionary<(string, int), uint>();

	internal static uint Bullets(string gearJson, int line)
	{
		if (Known.TryGetValue((gearJson, line), out var value))
		{
			return value;
		}
		return Known[(gearJson, line)] = Read(gearJson, line);
	}

	private static uint Read(string gearJson, int line)
	{
		if (gearJson.Length == 0)
		{
			return 0u;
		}
		try
		{
			PlayerDataBlock block = GameDataBlockBase<PlayerDataBlock>.GetBlock(1u);
			GearIDRange gear = new GearIDRange(gearJson);
			if (block == null)
			{
				return 0u;
			}
			float num = GameDataBlockBase<ArchetypeDataBlock>.GetBlock(HawReplayFoundation.Gear.ArchetypeId(gear))?.CostOfBullet ?? 0f;
			if (num <= 0f)
			{
				return 0u;
			}
			return (uint)Math.Max(0f, (float)(line switch
			{
				1 => block.AmmoSpecialMaxCap,
				0 => block.AmmoStandardMaxCap,
				_ => block.AmmoClassMaxCap,
			}) / num);
		}
		catch (Exception)
		{
			return 0u;
		}
	}
}
