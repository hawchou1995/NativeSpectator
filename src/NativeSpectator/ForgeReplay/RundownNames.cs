using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using HawReplayFoundation;
using HawReplayUI;
using GameData;
using Localization;

namespace ForgeReplay;

internal static class RundownNames
{
	private static readonly Dictionary<uint, string> Recorded = new Dictionary<uint, string>();

	private static readonly HashSet<uint> Failed = new HashSet<uint>();

	private static readonly Dictionary<uint, string> Official = new Dictionary<uint, string>
	{
		[32u] = "R1 DEVIATION",
		[33u] = "R2 INFECTION",
		[34u] = "R3 THE VESSEL",
		[37u] = "R4 CONTACT",
		[38u] = "R5 REBIRTH",
		[41u] = "R6 DESTINATION",
		[31u] = "R7 RISE",
		[35u] = "R8 DUALITY"
	};

	private static readonly Regex GameTitle = new Regex("RUNDOWN\\s*#(\\d+)(?:\\.\\d+)?\\s*TITLE:\\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline);

	private static readonly Regex Spaces = new Regex("\\s+");

	internal static string? Loaded(uint id)
	{
		try
		{
			LocalizedText localizedText = GameDataBlockBase<RundownDataBlock>.GetBlock(id)?.StorytellingData?._Title_k__BackingField;
			if ((object)localizedText == null)
			{
				return null;
			}
			string text = Spaces.Replace(Analysis.Untagged(GameText.Read(localizedText)), " ").Trim();
			if (text.Length == 0)
			{
				return null;
			}
			Match match = GameTitle.Match(text);
			return match.Success ? ("R" + match.Groups[1].Value + " " + match.Groups[2].Value.Trim()) : text;
		}
		catch (Exception ex)
		{
			if (Failed.Add(id))
			{
				Plugin.Logger.Error("Could not read the title of rundown " + id + ": " + ex);
			}
			return null;
		}
	}

	internal static void Learn(IEnumerable<ReplayEntry> entries)
	{
		foreach (ReplayEntry entry in entries)
		{
			ReplayHeader header = entry.Header;
			if (header != null)
			{
				string rundownName = header.RundownName;
				if (rundownName != null && rundownName.Length > 0)
				{
					Recorded[header.RundownId] = header.RundownName;
				}
			}
		}
	}

	private static LevelId? Level(ReplayEntry e)
	{
		ReplayHeader header = e.Header;
		if (header == null)
		{
			if (!LevelId.TryParse(e.Level, out var id))
			{
				return null;
			}
			return id;
		}
		return new LevelId(header.RundownId, header.Tier, header.Index);
	}

	internal static string? Name(ReplayEntry e)
	{
		ReplayHeader header = e.Header;
		if (header != null)
		{
			string rundownName = header.RundownName;
			if (rundownName != null && rundownName.Length > 0)
			{
				return header.RundownName;
			}
		}
		LevelId? levelId = Level(e);
		if (levelId.HasValue)
		{
			LevelId valueOrDefault = levelId.GetValueOrDefault();
			string text = Loaded(valueOrDefault.RundownId);
			if (text == null)
			{
				if (!Official.TryGetValue(valueOrDefault.RundownId, out string value))
				{
					if (!Recorded.TryGetValue(valueOrDefault.RundownId, out string value2))
					{
						return null;
					}
					return value2;
				}
				text = value;
			}
			return text;
		}
		return null;
	}

	internal static string? Code(ReplayEntry e)
	{
		LevelId? levelId = Level(e);
		if (levelId.HasValue)
		{
			LevelId valueOrDefault = levelId.GetValueOrDefault();
			if (valueOrDefault.IsValid)
			{
				return (char)(65 + valueOrDefault.Tier - 1) + (valueOrDefault.Index + 1).ToString(CultureInfo.InvariantCulture);
			}
		}
		return null;
	}

	internal static string? Refusal(ReplayEntry e)
	{
		LevelId? levelId = Level(e);
		if (levelId.HasValue)
		{
			LevelId valueOrDefault = levelId.GetValueOrDefault();
			string text = Name(e);
			return SoloDrop.Check(valueOrDefault) switch
			{
				SoloDropRefusal.None => null,
				SoloDropRefusal.LevelMissing => (text == null) ? ReplayList.Say("missing.unknown") : ReplayList.Say("missing.level", text, Code(e) ?? ""),
				_ => (text == null) ? ReplayList.Say("missing.unknown") : ReplayList.Say("missing.rundown", text),
			};
		}
		return ReplayList.Say("missing.unknown");
	}
}
