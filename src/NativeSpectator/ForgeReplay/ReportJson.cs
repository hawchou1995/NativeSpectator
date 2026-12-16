using System;
using System.Linq;
using System.Text.Json;

namespace ForgeReplay;

internal static class ReportJson
{
	internal static void Write(Utf8JsonWriter json, Analysis analysis, RunSummary? footer)
	{
		Utf8JsonWriter json2 = json;
		RunReport r = analysis.Report;
		json2.WriteStartObject("report");
		json2.WriteNumber("skippedEvents", analysis.Report?.SkippedEvents ?? 0);
		if (r == null)
		{
			json2.WriteEndObject();
			return;
		}
		json2.WriteStartObject("friendlyFire");
		json2.WriteBoolean("known", r.FriendlyFireKnown);
		json2.WriteStartArray("damageByAttackerThenVictim");
		for (int i = 0; i < 4; i++)
		{
			json2.WriteStartArray();
			for (int j = 0; j < 4; j++)
			{
				json2.WriteNumberValue(Math.Round(r.FriendlyDamage[j, i], 1));
			}
			json2.WriteEndArray();
		}
		json2.WriteEndArray();
		Row4("raysThatHitAPlayer", (int s) => r.FriendlyShots[s]);
		json2.WriteStartArray("takenKnown");
		for (int k = 0; k < 4; k++)
		{
			json2.WriteBooleanValue(r.HurtKnown[k]);
		}
		json2.WriteEndArray();
		json2.WriteEndObject();
		json2.WriteStartObject("downs");
		json2.WriteNumber("teamDownMs", r.TeamDownMs);
		Row4("downMs", (int s) => r.DownMsOf[s]);
		Row4("rescued", (int s) => r.RescuedOf[s]);
		Row4("meanRescueMs", (int s) => (r.RescuedOf[s] == 0) ? 0 : (r.RescueMsOf[s] / r.RescuedOf[s]));
		json2.WriteStartArray("list");
		foreach (DownLine down in r.Downs)
		{
			json2.WriteStartObject();
			json2.WriteNumber("ms", down.TimeMs);
			json2.WriteNumber("slot", down.Slot);
			json2.WriteString("cause", down.Cause.ToString());
			json2.WriteNumber("grab", down.Grab);
			json2.WriteNumber("enemy", down.EnemyDataId);
			json2.WriteNumber("attackerSlot", down.Attacker);
			json2.WriteNumber("downMs", down.DownMs);
			json2.WriteBoolean("rescued", down.Rescued);
			json2.WriteNumber("reviverSlot", down.Reviver);
			json2.WriteBoolean("estimated", down.Estimated);
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteEndObject();
		json2.WriteStartArray("weapons");
		foreach (WeaponStat item in from w in r.Weapons.Values
			orderby w.Slot, w.Damage descending
			select w)
		{
			json2.WriteStartObject();
			json2.WriteNumber("slot", item.Slot);
			json2.WriteNumber("wielded", item.Wielded);
			json2.WriteNumber("shots", item.Shots);
			json2.WriteNumber("hits", item.Hits);
			json2.WriteNumber("weak", item.Weak);
			json2.WriteNumber("backstabs", item.Backstabs);
			json2.WriteNumber("damage", Math.Round(item.Damage, 1));
			json2.WriteNumber("kills", item.Kills);
			if (item.AimKnown)
			{
				json2.WriteNumber("aimedShots", item.AimedShots);
			}
			else
			{
				json2.WriteNull("aimedShots");
			}
			json2.WriteBoolean("estimated", item.Estimated);
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteStartArray("enemies");
		foreach (EnemyTypeStat item2 in r.EnemyTypes())
		{
			json2.WriteStartObject();
			json2.WriteNumber("enemy", item2.DataId);
			json2.WriteNumber("appeared", item2.Appeared);
			json2.WriteNumber("killed", item2.Killed);
			json2.WriteNumber("escaped", item2.Escaped);
			json2.WriteNumber("meanKillSeconds", Math.Round(item2.MeanTtkSeconds, 1));
			json2.WriteNumber("meanDistanceMetres", Math.Round(item2.MeanDistance, 1));
			json2.WriteNumber("healthTaken", Math.Round(item2.HealthTaken, 1));
			json2.WriteNumber("overkillWasted", Math.Round(item2.Overkill, 1));
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteStartObject("resources");
		json2.WriteStartArray("ammoUsedPerPool");
		for (int l = 0; l < 4; l++)
		{
			json2.WriteStartArray();
			for (int m = 0; m < 3; m++)
			{
				json2.WriteNumberValue(r.AmmoUsed[l, m]);
			}
			json2.WriteEndArray();
		}
		json2.WriteEndArray();
		json2.WriteStartArray("ammoGainedPerPool");
		for (int n = 0; n < 4; n++)
		{
			json2.WriteStartArray();
			for (int num = 0; num < 3; num++)
			{
				json2.WriteNumberValue(r.AmmoGained[n, num]);
			}
			json2.WriteEndArray();
		}
		json2.WriteEndArray();
		Row4("ammoPickups", (int s) => r.AmmoPickups[s]);
		json2.WriteStartArray("suppliesGivenPerKind");
		for (int num2 = 0; num2 < 4; num2++)
		{
			json2.WriteStartArray();
			for (int num3 = 0; num3 < 3; num3++)
			{
				json2.WriteNumberValue(r.Gave[num2, num3]);
			}
			json2.WriteEndArray();
		}
		json2.WriteEndArray();
		json2.WriteStartArray("suppliesGotPerKind");
		for (int num4 = 0; num4 < 4; num4++)
		{
			json2.WriteStartArray();
			for (int num5 = 0; num5 < 3; num5++)
			{
				json2.WriteNumberValue(r.Got[num4, num5]);
			}
			json2.WriteEndArray();
		}
		json2.WriteEndArray();
		Row4("healedShareOfFullHealthEstimated", (int s) => Math.Round(r.HealedShare[s], 2));
		Row4("ammoRestoredEstimated", (int s) => r.AmmoRestored[s]);
		Row4("infectionClearedEstimated", (int s) => Math.Round(r.InfectionCleared[s], 1));
		Row4("packPickups", (int s) => r.PackPickupsBy[s]);
		Row4("boxesOpenedEstimated", (int s) => r.BoxesBy[s]);
		json2.WriteNumber("boxesOpenedByNobody", r.BoxesOpened.Count(((uint TimeMs, ulong Key, int Slot) b) => b.Slot < 0));
		json2.WriteEndObject();
		json2.WriteStartObject("tension");
		json2.WriteNumber("peak", r.PeakTension);
		json2.WriteNumber("peakMs", r.PeakTensionMs);
		json2.WriteStartArray("huntersPerSecond");
		foreach (ushort item3 in r.Tension)
		{
			json2.WriteNumberValue(item3);
		}
		json2.WriteEndArray();
		json2.WriteEndObject();
		json2.WriteStartObject("zones");
		json2.WriteStartArray("list");
		foreach (ZoneStat item4 in r.Zones.Values.OrderBy((ZoneStat z) => z.FirstMs))
		{
			json2.WriteStartObject();
			json2.WriteNumber("dimension", item4.Dimension);
			json2.WriteNumber("layer", item4.Layer);
			json2.WriteNumber("zone", item4.Zone);
			json2.WriteNumber("firstMs", item4.FirstMs);
			json2.WriteNumber("firstSlot", item4.FirstSlot);
			json2.WriteNumber("stayMs", item4.StayMs);
			json2.WriteNumber("doorOpenedBySlotEstimated", item4.OpenedBy);
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteStartArray("scans");
		foreach (ScanSpan scan in r.Scans)
		{
			json2.WriteStartObject();
			json2.WriteNumber("fromMs", scan.FromMs);
			json2.WriteNumber("doneMs", scan.DoneMs);
			json2.WriteNumber("slotsSeenInside", scan.Slots);
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteStartArray("terminals");
		foreach (TerminalSpan terminalSpan in r.TerminalSpans)
		{
			json2.WriteStartObject();
			json2.WriteNumber("slot", terminalSpan.Slot);
			json2.WriteNumber("fromMs", terminalSpan.FromMs);
			json2.WriteNumber("toMs", terminalSpan.ToMs);
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteStartArray("objectives");
		foreach (ObjectiveSpan objectiveSpan in r.ObjectiveSpans)
		{
			json2.WriteStartObject();
			json2.WriteNumber("layer", objectiveSpan.Layer);
			json2.WriteNumber("fromMs", objectiveSpan.FromMs);
			json2.WriteNumber("toMs", objectiveSpan.ToMs);
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteEndObject();
		json2.WriteStartArray("waves");
		foreach (WaveStat wave in r.Waves)
		{
			json2.WriteStartObject();
			json2.WriteNumber("startMs", wave.StartMs);
			json2.WriteNumber("endMs", wave.EndMs);
			json2.WriteBoolean("endRecorded", wave.Ended);
			json2.WriteNumber("wave", wave.WaveId);
			json2.WriteNumber("spawned", wave.Spawned);
			json2.WriteNumber("killedDuring", wave.Killed);
			json2.WriteNumber("playerDamage", Math.Round(wave.DamageTaken, 1));
			json2.WriteNumber("downs", wave.Downs);
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteStartArray("session");
		foreach (SessionLine item5 in r.Session)
		{
			json2.WriteStartObject();
			json2.WriteNumber("ms", item5.TimeMs);
			json2.WriteString("kind", item5.Kind.ToString());
			json2.WriteNumber("slot", item5.Slot);
			json2.WriteEndObject();
		}
		json2.WriteEndArray();
		json2.WriteStartObject("deployables");
		Row4("sentriesPlaced", (int s) => r.SentriesPlaced[s]);
		Row4("minesPlaced", (int s) => r.MinesPlaced[s]);
		Row4("foamFired", (int s) => r.FoamFired[s]);
		Row4("sentryDamageEstimated", (int s) => Math.Round(r.SentryDamage[s], 1));
		Row4("sentryKillsEstimated", (int s) => r.SentryKills[s]);
		json2.WriteEndObject();
		json2.WriteStartObject("curves");
		Curves("healthOf127", r.Health);
		Curves("infectionPercent", r.Infection);
		Curves("staminaPercentRecorderOnly", r.Stamina);
		json2.WriteEndObject();
		RecordingHealth recordingHealth = footer?.Health;
		if (recordingHealth != null)
		{
			json2.WriteStartObject("recording");
			json2.WriteNumber("lostSamples", recordingHealth.LostSamples);
			json2.WriteNumber("lostEvents", recordingHealth.LostEvents);
			json2.WriteNumber("hookFailures", recordingHealth.HookFailures);
			json2.WriteNumber("maxWriteQueue", recordingHealth.MaxQueue);
			json2.WriteStartArray("frameBinsUpperMs");
			double[] edges = RecordingHealth.Edges;
			foreach (double num7 in edges)
			{
				json2.WriteNumberValue((num7 > 1000000000.0) ? (-1.0) : num7);
			}
			json2.WriteEndArray();
			json2.WriteStartArray("frameBins");
			int[] bins = recordingHealth.Bins;
			foreach (int value2 in bins)
			{
				json2.WriteNumberValue(value2);
			}
			json2.WriteEndArray();
			json2.WriteNumber("hitches", recordingHealth.Hitches);
			json2.WriteStartArray("hitchList");
			foreach (var (value3, value4) in recordingHealth.HitchList)
			{
				json2.WriteStartObject();
				json2.WriteNumber("ms", value3);
				json2.WriteNumber("frameMs", value4);
				json2.WriteEndObject();
			}
			json2.WriteEndArray();
			json2.WriteEndObject();
		}
		json2.WriteEndObject();
		void Curves(string name, Series[] series)
		{
			json2.WriteStartArray(name);
			foreach (Series series2 in series)
			{
				json2.WriteStartArray();
				for (int num9 = 0; num9 < series2.Times.Count; num9++)
				{
					json2.WriteStartArray();
					json2.WriteNumberValue(series2.Times[num9]);
					json2.WriteNumberValue(series2.Values[num9]);
					json2.WriteEndArray();
				}
				json2.WriteEndArray();
			}
			json2.WriteEndArray();
		}
		void Row4(string name, Func<int, double> value)
		{
			json2.WriteStartArray(name);
			for (int num10 = 0; num10 < 4; num10++)
			{
				json2.WriteNumberValue(value(num10));
			}
			json2.WriteEndArray();
		}
	}
}
