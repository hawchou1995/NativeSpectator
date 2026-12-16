using System;
using System.Collections.Generic;

namespace ForgeUI;

public static class GameIcons
{
	public static readonly IReadOnlyList<GameIcon> All = new GameIcon[4]
	{
		new GameIcon("symbol_hostile", "The hollow triangle on an enemy's tag marker."),
		new GameIcon("cellUI_SmallTriangleFill", "A small filled triangle."),
		new GameIcon("CircleBigMiddleSize_Fill", "A filled circle."),
		new GameIcon("GUIX_Detail_BoxFilled_AA_Centered", "A filled square.")
	};

	public static bool Has(string item)
	{
		foreach (GameIcon item2 in All)
		{
			if (string.Equals(item2.Item, item, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}
}
