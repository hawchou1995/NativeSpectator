using System;

namespace ForgeReplay;

internal static class RatingMetrics
{
	internal static readonly string[] Dimensions = new string[6] { "output", "kills", "accuracy", "survival", "support", "mission" };

	internal static readonly RatingMetric[] All = new RatingMetric[8]
	{
		new RatingMetric("damagePerMinute", 0, LowerIsBetter: false),
		new RatingMetric("killsPerMinute", 1, LowerIsBetter: false),
		new RatingMetric("weakShare", 2, LowerIsBetter: false),
		new RatingMetric("takenPerMinute", 3, LowerIsBetter: true),
		new RatingMetric("downsPerMinute", 3, LowerIsBetter: true),
		new RatingMetric("rescuesPerMinute", 4, LowerIsBetter: false),
		new RatingMetric("gavePerMinute", 4, LowerIsBetter: false),
		new RatingMetric("interactionsPerMinute", 5, LowerIsBetter: false)
	};

	internal static int IndexOf(string key)
	{
		string key2 = key;
		return Array.FindIndex(All, (RatingMetric m) => m.Key == key2);
	}
}
