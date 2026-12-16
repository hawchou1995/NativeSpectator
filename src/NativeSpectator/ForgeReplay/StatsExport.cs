using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace ForgeReplay;

internal static class StatsExport
{
	internal static string PathOf(string recording)
	{
		return Path.ChangeExtension(recording, ".stats.forge");
	}

	internal static string Json(Analysis analysis, ReplayHeader header, uint durationMs, IReadOnlyList<Highlight> highlights, RunSummary? footer = null)
	{
		ReplayHeader header2 = header;
		Analysis analysis2 = analysis;
		using MemoryStream memoryStream = new MemoryStream();
		using Utf8JsonWriter utf8JsonWriter = new Utf8JsonWriter(memoryStream, new JsonWriterOptions
		{
			Indented = true
		});
		utf8JsonWriter.WriteStartObject();
		utf8JsonWriter.WriteNumber("schema", 1);
		utf8JsonWriter.WriteNumber("rundown", header2.RundownId);
		utf8JsonWriter.WriteNumber("tier", header2.Tier);
		utf8JsonWriter.WriteNumber("index", header2.Index);
		utf8JsonWriter.WriteString("recorder", header2.RecorderName);
		utf8JsonWriter.WriteBoolean("host", header2.RecorderIsHost);
		utf8JsonWriter.WriteNumber("durationMs", durationMs);
		utf8JsonWriter.WriteStartArray("players");
		for (int i = 0; i < 4; i++)
		{
			PlayerStats playerStats = analysis2.Players[i];
			utf8JsonWriter.WriteStartObject();
			utf8JsonWriter.WriteNumber("slot", i);
			foreach (PlayerEntry player in header2.Players)
			{
				if (player.Slot == i)
				{
					utf8JsonWriter.WriteString("name", player.Name);
				}
			}
			utf8JsonWriter.WriteNumber("rays", playerStats.Rays);
			utf8JsonWriter.WriteNumber("rayHits", playerStats.RayHits);
			utf8JsonWriter.WriteNumber("bulletHits", playerStats.BulletHits);
			utf8JsonWriter.WriteNumber("landed", playerStats.Landed);
			utf8JsonWriter.WriteNumber("weak", playerStats.Weak);
			utf8JsonWriter.WriteNumber("backstabs", playerStats.Backstabs);
			utf8JsonWriter.WriteString("damageQuality", ReplayFeed.Cell(StatRow.Damage, playerStats, analysis2, i, 0f).Quality.ToString().ToLowerInvariant());
			utf8JsonWriter.WriteNumber("bulletDamage", playerStats.BulletDamage);
			utf8JsonWriter.WriteNumber("meleeDamage", playerStats.MeleeDamage);
			utf8JsonWriter.WriteNumber("explosionDamage", playerStats.ExplosionDamage);
			utf8JsonWriter.WriteNumber("damageTaken", playerStats.DamageTaken);
			utf8JsonWriter.WriteNumber("takenShare", playerStats.TakenShare);
			utf8JsonWriter.WriteNumber("kills", playerStats.Kills);
			utf8JsonWriter.WriteNumber("downs", playerStats.Downs);
			utf8JsonWriter.WriteNumber("revives", playerStats.Revives);
			utf8JsonWriter.WriteNumber("rescues", playerStats.Rescues);
			utf8JsonWriter.WriteNumber("packs", playerStats.Packs);
			utf8JsonWriter.WriteNumber("supplied", playerStats.Supplied);
			utf8JsonWriter.WriteNumber("woken", playerStats.Woken);
			utf8JsonWriter.WriteNumber("mines", playerStats.Mines);
			utf8JsonWriter.WriteNumber("dodges", playerStats.Dodges);
			utf8JsonWriter.WriteStartArray("estimated");
			foreach (StatKind value in Enum.GetValues(typeof(StatKind)))
			{
				if (playerStats.Estimated(value))
				{
					utf8JsonWriter.WriteStringValue(value.ToString());
				}
			}
			utf8JsonWriter.WriteEndArray();
			utf8JsonWriter.WriteEndObject();
		}
		utf8JsonWriter.WriteEndArray();
		StatCell statCell = ReplayFeed.TeamDamage(analysis2.Players, analysis2, from slot in Enumerable.Range(0, 4)
			where ReplayFeed.EverHeld(slot, header2.Players, analysis2.Presence)
			select slot);
		utf8JsonWriter.WriteStartObject("team");
		utf8JsonWriter.WriteString("damageQuality", statCell.Quality.ToString().ToLowerInvariant());
		if (statCell.Quality == StatQuality.Empty)
		{
			utf8JsonWriter.WriteNull("damage");
		}
		else
		{
			utf8JsonWriter.WriteNumber("damage", double.Parse(statCell.Text, CultureInfo.InvariantCulture));
		}
		utf8JsonWriter.WriteEndObject();
		utf8JsonWriter.WriteStartArray("kills");
		foreach (KillLine kill in analysis2.Kills)
		{
			utf8JsonWriter.WriteStartObject();
			utf8JsonWriter.WriteNumber("ms", kill.TimeMs);
			utf8JsonWriter.WriteNumber("slot", kill.Killer);
			utf8JsonWriter.WriteNumber("kind", kill.Kind);
			utf8JsonWriter.WriteNumber("enemy", kill.EnemyDataId);
			utf8JsonWriter.WriteBoolean("exact", kill.Exact);
			utf8JsonWriter.WriteEndObject();
		}
		utf8JsonWriter.WriteEndArray();
		utf8JsonWriter.WriteStartArray("highlights");
		foreach (Highlight highlight in highlights)
		{
			utf8JsonWriter.WriteStartObject();
			utf8JsonWriter.WriteNumber("ms", highlight.TimeMs);
			utf8JsonWriter.WriteString("kind", highlight.Kind.ToString());
			utf8JsonWriter.WriteNumber("slot", highlight.Slot);
			utf8JsonWriter.WriteNumber("count", highlight.Count);
			utf8JsonWriter.WriteEndObject();
		}
		utf8JsonWriter.WriteEndArray();
		utf8JsonWriter.WriteStartArray("notes");
		foreach (NoteLine note in analysis2.Notes)
		{
			utf8JsonWriter.WriteStartObject();
			utf8JsonWriter.WriteNumber("ms", note.TimeMs);
			utf8JsonWriter.WriteString("mod", note.ModId);
			utf8JsonWriter.WriteString("kind", note.Kind);
			utf8JsonWriter.WriteString("payload", note.Payload);
			utf8JsonWriter.WriteBoolean("mark", note.Mark);
			utf8JsonWriter.WriteEndObject();
		}
		utf8JsonWriter.WriteEndArray();
		ReportJson.Write(utf8JsonWriter, analysis2, footer);
		utf8JsonWriter.WriteEndObject();
		utf8JsonWriter.Flush();
		return Encoding.UTF8.GetString(memoryStream.GetBuffer(), 0, (int)memoryStream.Length);
	}
}
