using System;
using System.Collections.Generic;
using HawReplayFoundation;
using HawReplayUI;
using GameData;
using Gear;

namespace ForgeReplay;

internal static class GearTypeNames
{
	private static readonly Dictionary<string, string> Known = new Dictionary<string, string>();

	internal static string Name(string loadout, int line)
	{
		string text = ReplayFeed.GearName(loadout, line);
		if (text.Length == 0)
		{
			return "";
		}
		string text2 = loadout.Split('\n')[line];
		if (Known.TryGetValue(text2, out string value))
		{
			return value;
		}
		string text3 = "";
		try
		{
			text3 = Read(text2, line);
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("A gear's type name could not be read: " + ex.Message);
		}
		return Known[text2] = ((text3.Length > 0) ? text3 : text);
	}

	private static string Read(string json, int line)
	{
		GearIDRange gearIDRange = new GearIDRange(json);
		GearCategoryDataBlock block = GameDataBlockBase<GearCategoryDataBlock>.GetBlock(gearIDRange.GetCompID(eGearComponent.Category));
		if (block == null)
		{
			return "";
		}
		switch (line)
		{
		case 2:
		{
			string text2 = GameText.Read(block.PublicName);
			object obj;
			if (text2.Length <= 0)
			{
				obj = GameDataBlockBase<MeleeArchetypeDataBlock>.GetBlock(block.MeleeArchetype)?.PublicName;
				if (obj == null)
				{
					return "";
				}
			}
			else
			{
				obj = text2;
			}
			return (string)obj;
		}
		case 3:
			return GameText.Read(block.PublicName);
		default:
		{
			ArchetypeDataBlock block2 = GameDataBlockBase<ArchetypeDataBlock>.GetBlock(HawReplayFoundation.Gear.ArchetypeId(gearIDRange));
			string text = ((block2 != null) ? GameText.Read(block2.PublicName) : "");
			if (text.Length <= 0)
			{
				return GameText.Read(block.PublicName);
			}
			return text;
		}
		}
	}
}
