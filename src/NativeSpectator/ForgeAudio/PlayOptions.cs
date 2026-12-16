using System.Collections.Generic;

namespace ForgeAudio;

public sealed class PlayOptions
{
	private static readonly Dictionary<float, PlayOptions> Gains = new Dictionary<float, PlayOptions>();

	public float Gain { get; init; } = 1f;

	public float? Pitch { get; init; }

	public int? Variant { get; init; }

	public float StartSeconds { get; init; }

	public bool IsSelf { get; init; }

	public int? Dimension { get; init; }

	public object? Emitter { get; init; }

	internal bool Prewarm { get; init; }

	public static PlayOptions OfGain(float gain)
	{
		if (!Gains.TryGetValue(gain, out PlayOptions value))
		{
			Dictionary<float, PlayOptions> gains = Gains;
			PlayOptions obj = new PlayOptions
			{
				Gain = gain
			};
			value = obj;
			gains.Add(gain, obj);
		}
		return value;
	}
}
