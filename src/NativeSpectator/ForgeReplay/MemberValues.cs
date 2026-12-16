using System.Linq;

namespace ForgeReplay;

internal sealed class MemberValues
{
	internal readonly double?[] Value = new double?[RatingMetrics.All.Length];

	internal uint Estimated;

	internal bool Any => Value.Any((double? v) => v.HasValue);

	internal static MemberValues Read(Analysis analysis, int slot, uint durationMs, float fullHealth)
	{
		Analysis analysis2 = analysis;
		MemberValues i = new MemberValues();
		double num = (double)durationMs / 60000.0;
		if (num <= 0.0)
		{
			return i;
		}
		PlayerStats p = analysis2.Players[slot];
		Put("damagePerMinute", StatRow.Damage, (double)(p.BulletDamage + p.MeleeDamage + p.ExplosionDamage) / num);
		Put("killsPerMinute", StatRow.Kills, (double)p.Kills / num);
		Put("weakShare", StatRow.WeakSpots, (p.Landed == 0) ? null : new double?((double)p.Weak / (double)p.Landed));
		Put("takenPerMinute", StatRow.Taken, (double)(analysis2.HurtExact(slot) ? p.DamageTaken : (p.TakenShare * fullHealth)) / num);
		Put("downsPerMinute", StatRow.Downs, (double)p.Downs / num);
		Put("rescuesPerMinute", StatRow.Rescues, (double)p.Rescues / num);
		RunReport report = analysis2.Report;
		if (report != null)
		{
			if (analysis2.Exact || analysis2.HostWhole || slot == analysis2.RecorderSlot)
			{
				int num2 = 0;
				for (int j = 0; j < 3; j++)
				{
					num2 += report.Gave[slot, j];
				}
				i.Value[RatingMetrics.IndexOf("gavePerMinute")] = (double)num2 / num;
			}
			int num3 = report.TerminalSpans.Count((TerminalSpan t) => t.Slot == slot) + report.Scans.Count((ScanSpan s) => ((s.Slots >> slot) & 1) != 0) + report.Doors.Count((DoorOpen d) => d.Slot == slot);
			i.Value[RatingMetrics.IndexOf("interactionsPerMinute")] = (double)num3 / num;
		}
		return i;
		void Put(string key, StatRow row, double? value)
		{
			StatCell statCell = ReplayFeed.Cell(row, p, analysis2, slot, fullHealth);
			if (statCell.Quality != StatQuality.Empty && value.HasValue)
			{
				int num4 = RatingMetrics.IndexOf(key);
				i.Value[num4] = value;
				if (statCell.Quality == StatQuality.Estimate)
				{
					i.Estimated |= (uint)(1 << num4);
				}
			}
		}
	}
}
