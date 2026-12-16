using System;

namespace ForgeReplay;

internal sealed class RatingCacheEntry
{
	public string Fingerprint { get; set; } = "";

	public uint DurationMs { get; set; }

	public double?[][] Members { get; set; } = Array.Empty<double?[]>();

	public int[] Slots { get; set; } = Array.Empty<int>();

	public uint[] Estimated { get; set; } = Array.Empty<uint>();

}
