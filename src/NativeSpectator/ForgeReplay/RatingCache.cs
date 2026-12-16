using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ForgeReplay;

internal sealed class RatingCache
{
	internal const int MaxRecordings = 500;

	private static readonly JsonSerializerOptions Json = new JsonSerializerOptions
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase
	};

	public string SchemaVersion { get; set; } = "1.0.0";

	public SortedDictionary<string, RatingCacheEntry> Recordings { get; set; } = new SortedDictionary<string, RatingCacheEntry>(StringComparer.Ordinal);

	internal static RatingCache Read(string text)
	{
		try
		{
			RatingCache ratingCache = JsonSerializer.Deserialize<RatingCache>(text, Json);
			if (ratingCache == null || ratingCache.SchemaVersion != "1.0.0")
			{
				return new RatingCache();
			}
			foreach (string item in (from r in ratingCache.Recordings
				where r.Value.Members.Any((double?[] m) => m == null || m.Length != RatingMetrics.All.Length) || r.Value.Slots.Length != r.Value.Members.Length || r.Value.Estimated.Length != r.Value.Members.Length
				select r.Key).ToList())
			{
				ratingCache.Recordings.Remove(item);
			}
			return ratingCache;
		}
		catch (JsonException)
		{
			return new RatingCache();
		}
	}

	internal bool Has(string name, string fingerprint)
	{
		if (Recordings.TryGetValue(name, out RatingCacheEntry value))
		{
			return value.Fingerprint == fingerprint;
		}
		return false;
	}

	internal void Put(string name, string fingerprint, uint durationMs, IEnumerable<(int Slot, MemberValues Values)> members)
	{
		(int, MemberValues)[] source = members.Where<(int, MemberValues)>(((int Slot, MemberValues Values) m) => m.Values.Any).ToArray();
		Recordings[name] = new RatingCacheEntry
		{
			Fingerprint = fingerprint,
			DurationMs = durationMs,
			Members = source.Select(((int Slot, MemberValues Values) m) => m.Values.Value).ToArray(),
			Slots = source.Select(((int Slot, MemberValues Values) m) => m.Slot).ToArray(),
			Estimated = source.Select(((int Slot, MemberValues Values) m) => m.Values.Estimated).ToArray()
		};
		while (Recordings.Count > 500)
		{
			Recordings.Remove(Recordings.Keys.First());
		}
	}

	internal MemberValues? MemberOf(string name, int slot)
	{
		if (!Recordings.TryGetValue(name, out RatingCacheEntry value))
		{
			return null;
		}
		int num = Array.IndexOf(value.Slots, slot);
		if (num < 0)
		{
			return null;
		}
		MemberValues memberValues = new MemberValues
		{
			Estimated = value.Estimated[num]
		};
		for (int i = 0; i < memberValues.Value.Length; i++)
		{
			memberValues.Value[i] = value.Members[num][i];
		}
		return memberValues;
	}

	internal string Write()
	{
		return JsonSerializer.Serialize(this, Json);
	}
}
