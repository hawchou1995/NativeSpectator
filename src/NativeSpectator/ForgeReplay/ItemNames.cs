using System;
using System.Collections.Generic;
using GameData;

namespace ForgeReplay;

internal static class ItemNames
{
	private static readonly Dictionary<uint, string> Known = new Dictionary<uint, string>();

	internal static string Name(uint itemId)
	{
		if (itemId == 0)
		{
			return "";
		}
		if (Known.TryGetValue(itemId, out string value))
		{
			return value;
		}
		try
		{
			value = GameDataBlockBase<ItemDataBlock>.GetBlock(itemId)?.publicName ?? "";
		}
		catch (Exception ex)
		{
			Plugin.Logger.ErrorOnce("An item's name could not be read: " + ex.Message);
			value = "";
		}
		return Known[itemId] = value;
	}
}
