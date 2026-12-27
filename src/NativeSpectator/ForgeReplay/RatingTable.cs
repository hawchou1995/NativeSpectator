using System;
using System.Collections.Generic;
using System.Text.Json;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class RatingTable
{
	internal const double OwnerScore = 0.91;

	internal const double LowScore = 0.14;

	internal int MinSeconds { get; private init; }

	internal int MinDimensions { get; private init; }

	internal IReadOnlyList<RatingGrade> Grades { get; private init; } = Array.Empty<RatingGrade>();

	internal RatingAnchor[] Anchors { get; private init; } = Array.Empty<RatingAnchor>();

	internal static RatingTable Parse(string json)
	{
		using JsonDocument jsonDocument = JsonDocument.Parse(json);
		JsonElement root = jsonDocument.RootElement;
		if (!FormatVersion.Matches(root))
		{
			throw new FormatException("rating.forge: schemaVersion must be the string 1.0.0.");
		}
		int minSeconds = Int("minSeconds", 0);
		int num = Int("minDimensions", 1);
		if (num > RatingMetrics.Dimensions.Length)
		{
			throw new FormatException("rating.forge: minDimensions is more than the " + RatingMetrics.Dimensions.Length + " dimensions.");
		}
		if (!root.TryGetProperty("grades", out var value) || value.ValueKind != JsonValueKind.Array || value.GetArrayLength() < 2)
		{
			throw new FormatException("rating.forge: grades must list at least two grades, best first.");
		}
		List<RatingGrade> list = new List<RatingGrade>();
		foreach (JsonElement item in value.EnumerateArray())
		{
			if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("name", out var value2) || value2.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(value2.GetString()) || !item.TryGetProperty("from", out var value3) || value3.ValueKind != JsonValueKind.Number)
			{
				throw new FormatException("rating.forge: a grade is {\"name\": text, \"from\": number}.");
			}
			list.Add(new RatingGrade(value2.GetString(), value3.GetDouble()));
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (list[i].From < 0.0 || list[i].From > 1.0 || (i > 0 && list[i].From >= list[i - 1].From))
			{
				throw new FormatException("rating.forge: the grades' \"from\" must fall from the best grade to the worst, inside 0 to 1.");
			}
		}
		if (list[list.Count - 1].From != 0.0)
		{
			throw new FormatException("rating.forge: the worst grade must start at 0.");
		}
		if (!root.TryGetProperty("metrics", out var value4) || value4.ValueKind != JsonValueKind.Object)
		{
			throw new FormatException("rating.forge: metrics must be an object.");
		}
		foreach (JsonProperty item2 in value4.EnumerateObject())
		{
			if (RatingMetrics.IndexOf(item2.Name) < 0)
			{
				throw new FormatException("rating.forge: the metric " + item2.Name + " is not one this version measures.");
			}
		}
		RatingAnchor[] array = new RatingAnchor[RatingMetrics.All.Length];
		for (int j = 0; j < array.Length; j++)
		{
			RatingMetric ratingMetric = RatingMetrics.All[j];
			if (!value4.TryGetProperty(ratingMetric.Key, out var value5))
			{
				throw new FormatException("rating.forge: the metric " + ratingMetric.Key + " is missing.");
			}
			if (value5.ValueKind != JsonValueKind.Object || !value5.TryGetProperty("owner", out var value6) || value6.ValueKind != JsonValueKind.Number || !value5.TryGetProperty("low", out var value7) || value7.ValueKind != JsonValueKind.Number)
			{
				throw new FormatException("rating.forge: " + ratingMetric.Key + " must be {\"owner\": number, \"low\": number}.");
			}
			double @double = value6.GetDouble();
			double double2 = value7.GetDouble();
			if (!double.IsFinite(@double) || !double.IsFinite(double2) || @double == double2)
			{
				throw new FormatException("rating.forge: the anchors of " + ratingMetric.Key + " must be two different numbers.");
			}
			if (ratingMetric.LowerIsBetter ? (@double >= double2) : (@double <= double2))
			{
				throw new FormatException("rating.forge: the owner anchor of " + ratingMetric.Key + " must be " + (ratingMetric.LowerIsBetter ? "below" : "above") + " its low anchor.");
			}
			array[j] = new RatingAnchor(@double, double2);
		}
		return new RatingTable
		{
			MinSeconds = minSeconds,
			MinDimensions = num,
			Grades = list,
			Anchors = array
		};
		int Int(string name, int least)
		{
			if (!root.TryGetProperty(name, out var value8) || value8.ValueKind != JsonValueKind.Number || !value8.TryGetInt32(out var value9) || value9 < least)
			{
				throw new FormatException("rating.forge: " + name + " must be a whole number of at least " + least + ".");
			}
			return value9;
		}
	}

	internal double Score(int metric, double value)
	{
		RatingAnchor ratingAnchor = Anchors[metric];
		return Math.Clamp(0.14 + (value - ratingAnchor.Low) / (ratingAnchor.Owner - ratingAnchor.Low) * 0.77, 0.0, 1.0);
	}

	internal int GradeOf(double score)
	{
		for (int i = 0; i < Grades.Count; i++)
		{
			if (score >= Grades[i].From)
			{
				return i;
			}
		}
		return Grades.Count - 1;
	}
}
