using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForgeReplay;

internal static class ReplayFeed
{
	internal static readonly StatRow[] Rows = (StatRow[])Enum.GetValues(typeof(StatRow));

	internal static readonly StatRow[] InferredRows = new StatRow[7]
	{
		StatRow.Taken,
		StatRow.Rescues,
		StatRow.Packs,
		StatRow.Supplied,
		StatRow.Woken,
		StatRow.Mines,
		StatRow.Dodges
	};

	internal const float BossHealth = 1000f;

	private const int MiniBossClass = 3;

	private const int LoadoutLines = 4;

	internal static string Key(StatRow row)
	{
		return "stats." + row.ToString().ToLowerInvariant();
	}

	internal static StatCell Cell(StatRow row, PlayerStats p, Analysis analysis, int slot, float fullHealth)
	{
		bool settled = analysis.Settled;
		int recorderSlot = analysis.RecorderSlot;
		switch (row)
		{
		case StatRow.Kills:
			if (!analysis.KillsKnown(slot))
			{
				return Show(StatQuality.Empty, "");
			}
			return Show(p.Estimated(StatKind.Kill) ? StatQuality.Estimate : StatQuality.Exact, Whole(p.Kills));
		case StatRow.Damage:
			if (!analysis.DamageKnown(slot))
			{
				return Show(StatQuality.Empty, "");
			}
			return Show((p.Estimated(StatKind.Bullet) || p.Estimated(StatKind.Melee) || p.Estimated(StatKind.Explosion)) ? StatQuality.Estimate : StatQuality.Exact, Amount(p.BulletDamage + p.MeleeDamage + p.ExplosionDamage));
		case StatRow.WeakSpots:
			if (!analysis.HitsKnown(slot))
			{
				return Show(StatQuality.Empty, "");
			}
			return Show(StatQuality.Exact, (p.Landed == 0) ? "0" : (p.Weak + "/" + p.Landed + "  " + (100f * (float)p.Weak / (float)p.Landed).ToString("0", CultureInfo.InvariantCulture) + "%"));
		case StatRow.Backstabs:
			if (!analysis.HitsKnown(slot))
			{
				return Show(StatQuality.Empty, "");
			}
			return Show(StatQuality.Exact, Whole(p.Backstabs));
		case StatRow.Hits:
		{
			if (p.Rays == 0)
			{
				return Show(StatQuality.Exact, "0");
			}
			bool flag = slot == recorderSlot;
			int num = ((settled && !flag) ? Math.Min(p.BulletHits, p.Rays) : p.RayHits);
			return Show((!(settled || flag)) ? StatQuality.Estimate : StatQuality.Exact, num + "/" + p.Rays + "  " + (100f * (float)num / (float)p.Rays).ToString("0", CultureInfo.InvariantCulture) + "%", num != 0);
		}
		case StatRow.Taken:
			if (analysis.HurtExact(slot))
			{
				return Show(StatQuality.Exact, Amount(p.DamageTaken));
			}
			if (!analysis.Estimable(StatKind.TakenShare, slot) || !(fullHealth > 0f))
			{
				return Show(StatQuality.Empty, "");
			}
			return Show(StatQuality.Estimate, Amount(p.TakenShare * fullHealth));
		case StatRow.Downs:
			return Show(StatQuality.Exact, Whole(p.Downs));
		case StatRow.Revives:
			return Show(StatQuality.Exact, Whole(p.Revives));
		case StatRow.Rescues:
			return Counted(analysis, p, StatKind.Rescue, slot, p.Rescues);
		case StatRow.Packs:
			return Counted(analysis, p, StatKind.Pack, slot, p.Packs);
		case StatRow.Supplied:
			return Counted(analysis, p, StatKind.Supplied, slot, p.Supplied);
		case StatRow.Woken:
			return Counted(analysis, p, StatKind.Woken, slot, p.Woken);
		case StatRow.Mines:
			return Counted(analysis, p, StatKind.Mine, slot, p.Mines);
		default:
			return Counted(analysis, p, StatKind.Dodge, slot, p.Dodges);
		}
	}

	internal static StatCell TeamDamage(PlayerStats[] players, Analysis analysis, IEnumerable<int> slots)
	{
		float num = 0f;
		bool flag = false;
		foreach (int slot in slots)
		{
			StatCell statCell = Cell(StatRow.Damage, players[slot], analysis, slot, 0f);
			if (statCell.Quality == StatQuality.Empty)
			{
				return Show(StatQuality.Empty, "");
			}
			flag |= statCell.Quality == StatQuality.Estimate;
			num += players[slot].BulletDamage + players[slot].MeleeDamage + players[slot].ExplosionDamage;
		}
		return Show(flag ? StatQuality.Estimate : StatQuality.Exact, Amount(num));
	}

	private static StatCell Counted(Analysis analysis, PlayerStats p, StatKind kind, int slot, int count)
	{
		if (count > 0)
		{
			return Show(p.Estimated(kind) ? StatQuality.Estimate : StatQuality.Exact, Whole(count));
		}
		if (!analysis.Estimable(kind, slot))
		{
			return Show(StatQuality.Empty, "");
		}
		return Show(StatQuality.Exact, "0");
	}

	private static StatCell Show(StatQuality quality, string value, bool nonZero = true)
	{
		if (quality == StatQuality.Estimate && (value == "0" || !nonZero))
		{
			quality = StatQuality.Exact;
		}
		return new StatCell((quality == StatQuality.Empty) ? "—" : value, quality);
	}

	internal static bool NotableKill(bool scoutRole, int enemyClass, float health)
	{
		if (!scoutRole)
		{
			return Boss(enemyClass, health);
		}
		return true;
	}

	internal static bool Boss(int enemyClass, float health)
	{
		if (enemyClass >= 3)
		{
			return health >= 1000f;
		}
		return false;
	}

	internal static bool Big(int enemyClass)
	{
		return enemyClass >= 3;
	}

	private static string Whole(int value)
	{
		return value.ToString(CultureInfo.InvariantCulture);
	}

	private static string Amount(float value)
	{
		return value.ToString("0", CultureInfo.InvariantCulture);
	}

	internal static SlotHolder Holder(int slot, uint timeMs, IReadOnlyList<PlayerEntry> header, IReadOnlyList<PresenceLine> presence, string fallback)
	{
		bool flag = false;
		bool known = false;
		string name = fallback;
		string text = "";
		foreach (PlayerEntry item in header)
		{
			if (item.Slot == slot)
			{
				flag = (known = true);
				name = item.Name;
				text = item.Loadout;
			}
		}
		foreach (PresenceLine item2 in presence)
		{
			if (item2.TimeMs > timeMs)
			{
				break;
			}
			if (item2.Slot != slot)
			{
				continue;
			}
			flag = item2.Joined;
			known = true;
			if (item2.Joined)
			{
				if (item2.Name != null)
				{
					name = item2.Name;
				}
				if (item2.Loadout != null)
				{
					text = item2.Loadout;
				}
			}
		}
		return new SlotHolder(flag, name, flag ? Completed(slot, timeMs, text, presence) : text, known);
	}

	private static string Completed(int slot, uint timeMs, string loadout, IReadOnlyList<PresenceLine> presence)
	{
		string[] array = loadout.Split('\n');
		bool flag = false;
		for (int i = 0; i < 4; i++)
		{
			if (i >= array.Length || array[i].Trim().Length == 0)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			return loadout;
		}
		string[] array2 = new string[Math.Max(4, array.Length)];
		for (int j = 0; j < array2.Length; j++)
		{
			array2[j] = ((j < array.Length) ? array[j] : "");
		}
		foreach (PresenceLine item in presence)
		{
			if (item.Slot != slot || !item.Joined || item.Loadout == null)
			{
				continue;
			}
			string[] array3 = item.Loadout.Split('\n');
			for (int k = 0; k < 4 && k < array3.Length; k++)
			{
				if (array2[k].Trim().Length == 0 && array3[k].Trim().Length > 0)
				{
					array2[k] = array3[k];
				}
			}
		}
		return string.Join("\n", array2);
	}

	internal static int PresenceUpTo(IReadOnlyList<PresenceLine> presence, uint timeMs)
	{
		int i;
		for (i = 0; i < presence.Count && presence[i].TimeMs <= timeMs; i++)
		{
		}
		return i;
	}

	internal static bool EverHeld(int slot, IReadOnlyList<PlayerEntry> header, IReadOnlyList<PresenceLine> presence)
	{
		foreach (PlayerEntry item in header)
		{
			if (item.Slot == slot)
			{
				return true;
			}
		}
		foreach (PresenceLine item2 in presence)
		{
			if (item2.Slot == slot && item2.Joined)
			{
				return true;
			}
		}
		return false;
	}

	internal static int NextChat(IReadOnlyList<ChatLine> chat, uint timeMs)
	{
		int i;
		for (i = 0; i < chat.Count && chat[i].TimeMs < timeMs; i++)
		{
		}
		return i;
	}

	internal static string GearName(string loadout, int line)
	{
		string[] array = loadout.Split('\n');
		if (line < 0 || line >= array.Length)
		{
			return "";
		}
		string text = array[line];
		int num = text.IndexOf("\"Name\":\"", StringComparison.Ordinal);
		if (num < 0)
		{
			return "";
		}
		int num2 = num + 8;
		int num3 = text.IndexOf('"', num2);
		if (num3 >= 0)
		{
			return text.Substring(num2, num3 - num2);
		}
		return "";
	}
}
