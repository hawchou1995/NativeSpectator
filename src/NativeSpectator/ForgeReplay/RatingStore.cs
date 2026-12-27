using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using BepInEx;
using HawReplayFoundation;

namespace ForgeReplay;

internal static class RatingStore
{
	private const string CacheFile = "member-ratings.json";

	private static RatingTable? _table;

	private static bool _tableRead;

	private static RatingCache? _cache;

	private static bool _dirty;

	private static readonly HashSet<string> _skipped = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	internal static RatingTable? Table
	{
		get
		{
			if (_tableRead)
			{
				return _table;
			}
			_tableRead = true;
			string text = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? ".", "rating.forge");
			try
			{
				_table = RatingTable.Parse(File.ReadAllText(text));
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is FormatException || ex is JsonException) ? 1 : 0) != 0)
			{
				Plugin.Logger.Error("rating.forge (" + text + ") cannot be used, members are not rated: " + ex.Message);
			}
			return _table;
		}
	}

	private static string CachePath => Path.Combine(Paths.CachePath, "ForgeReplay", "member-ratings.json");

	private static RatingCache Cache
	{
		get
		{
			if (_cache != null)
			{
				return _cache;
			}
			try
			{
				_cache = (File.Exists(CachePath) ? RatingCache.Read(File.ReadAllText(CachePath)) : new RatingCache());
			}
			catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
			{
				Plugin.Logger.Error("The member rating cache cannot be read, it starts again: " + ex.Message);
				_cache = new RatingCache();
			}
			return _cache;
		}
	}

	private static string Fingerprint(string path)
	{
		FileInfo fileInfo = new FileInfo(path);
		return fileInfo.Length + "-" + fileInfo.LastWriteTimeUtc.Ticks;
	}

	internal static bool Has(string path)
	{
		if (!_skipped.Contains(path))
		{
			return Cache.Has(Path.GetFileName(path), Fingerprint(path));
		}
		return true;
	}

	internal static void Skip(string path)
	{
		_skipped.Add(path);
	}

	internal static void Record(string path, ReplayHeader header, Analysis analysis)
	{
		ReplayHeader header2 = header;
		Analysis analysis2 = analysis;
		if (Table != null)
		{
			uint duration = analysis2.Source?.DurationMs ?? 0;
			float health = ReplayScreen.FullHealth();
			IEnumerable<(int, MemberValues)> members = from slot in Enumerable.Range(0, 4)
				where ReplayFeed.EverHeld(slot, header2.Players, analysis2.Presence)
				select (slot: slot, MemberValues.Read(analysis2, slot, duration, health));
			Cache.Put(Path.GetFileName(path), Fingerprint(path), duration, members);
			_dirty = true;
		}
	}

	internal static void Flush()
	{
		if (!_dirty || _cache == null)
		{
			return;
		}
		_dirty = false;
		try
		{
			Store.WriteText(CachePath, _cache.Write());
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			Plugin.Logger.Error("The member rating cache could not be written: " + ex.Message);
		}
	}

	internal static MemberRating?[]? OfRecording(string path)
	{
		RatingTable table = Table;
		if (table == null)
		{
			return null;
		}
		string fileName = Path.GetFileName(path);
		if (!Cache.Recordings.TryGetValue(fileName, out RatingCacheEntry value) || value.DurationMs < (long)table.MinSeconds * 1000L)
		{
			return null;
		}
		MemberRating[] array = new MemberRating[4];
		for (int i = 0; i < 4; i++)
		{
			int num = i;
			MemberValues memberValues = Cache.MemberOf(fileName, i);
			array[num] = ((memberValues != null) ? MemberRating.Rate(table, memberValues) : null);
		}
		return array;
	}

	internal static MemberRating? Rate(Analysis analysis, int slot)
	{
		RatingTable table = Table;
		if (table == null)
		{
			return null;
		}
		uint num = analysis.Source?.DurationMs ?? 0;
		if (num < (long)table.MinSeconds * 1000L)
		{
			return null;
		}
		return MemberRating.Rate(table, MemberValues.Read(analysis, slot, num, ReplayScreen.FullHealth()));
	}
}
