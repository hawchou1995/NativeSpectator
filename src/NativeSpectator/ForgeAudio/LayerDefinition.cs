using System;

namespace ForgeAudio;

internal sealed class LayerDefinition
{
	internal string[] Clips = Array.Empty<string>();

	internal float OffsetMs;

	internal float Gain = 1f;

	internal float RangeStart;

	internal float RangeEnd = -1f;

	internal float FadeInMs;

	internal float FadeOutMs;

	internal float PitchMin = 1f;

	internal float PitchMax = 1f;

	internal float DistanceMin;

	internal float DistanceMax = float.PositiveInfinity;

	internal float LowpassHz;

	internal bool IsPlain
	{
		get
		{
			if (OffsetMs == 0f && Gain == 1f && RangeStart == 0f && RangeEnd < 0f && FadeInMs == 0f && FadeOutMs == 0f && PitchMin == 1f && PitchMax == 1f && DistanceMin == 0f && float.IsPositiveInfinity(DistanceMax))
			{
				return LowpassHz == 0f;
			}
			return false;
		}
	}
}
