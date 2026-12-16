using System;

namespace ForgeAudio;

internal sealed class BusDefinition
{
	internal string Name = "";

	internal AudioCategory Category;

	internal float Gain = 1f;

	internal int Seats;

	internal AudioCategory[] Duck = Array.Empty<AudioCategory>();

	internal float DuckDb = 6f;

	internal int DuckMask;
}
