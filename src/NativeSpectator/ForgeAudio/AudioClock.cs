using System.Diagnostics;

namespace ForgeAudio;

internal static class AudioClock
{
	internal static double Now => (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
}
