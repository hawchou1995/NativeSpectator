using System;
using System.Globalization;

namespace ForgeCore;

public readonly record struct LevelId(uint RundownId, int Tier, int Index)
{
	public string Coordinate => RundownId.ToString(CultureInfo.InvariantCulture) + "-" + (char)(65 + Tier - 1) + (Index + 1).ToString(CultureInfo.InvariantCulture);

	public bool IsValid
	{
		get
		{
			if (RundownId != 0)
			{
				int tier = Tier;
				if (tier >= 1 && tier <= 5)
				{
					return Index >= 0;
				}
			}
			return false;
		}
	}

	public static bool TryParse(string? text, out LevelId id)
	{
		id = default(LevelId);
		if (text == null)
		{
			return false;
		}
		int num = text.IndexOf('-');
		if (num <= 0 || num + 2 >= text.Length)
		{
			return false;
		}
		if (!uint.TryParse(text.AsSpan(0, num), NumberStyles.None, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		char c = char.ToUpperInvariant(text[num + 1]);
		if ((c < 'A' || c > 'E') ? true : false)
		{
			return false;
		}
		if (!int.TryParse(text.AsSpan(num + 2), NumberStyles.None, CultureInfo.InvariantCulture, out var result2) || result2 < 1)
		{
			return false;
		}
		LevelId levelId = new LevelId(result, c - 65 + 1, result2 - 1);
		if (!levelId.IsValid)
		{
			return false;
		}
		id = levelId;
		return true;
	}
}
