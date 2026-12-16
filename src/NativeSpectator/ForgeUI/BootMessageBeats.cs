using System;

namespace ForgeUI;

public sealed class BootMessageBeats
{
	public float IgniteEnd { get; init; } = 0.12f;

	public float BracketsStart { get; init; } = 0.04f;

	public float BracketsEnd { get; init; } = 0.2f;

	public float HeaderStart { get; init; } = 0.08f;

	public float HeaderEnd { get; init; } = 0.32f;

	public float[] FillTimes { get; init; } = new float[5] { 0.15f, 0.5f, 0.75f, 1.15f, 1.3f };

	public float[] FillValues { get; init; } = new float[5] { 0f, 0.35f, 0.48f, 0.92f, 1f };

	public float StallStart { get; init; } = 0.5f;

	public float StallEnd { get; init; } = 0.78f;

	public float BarFlash { get; init; } = 0.08f;

	public float[] CheckStarts { get; init; } = new float[5] { 0.42f, 0.58f, 0.74f, 0.9f, 1.06f };

	public float CheckType { get; init; } = 0.1f;

	public float CheckOk { get; init; } = 0.12f;

	public float CheckStamp { get; init; } = 0.08f;

	public float ChecksFade { get; init; } = 1.6f;

	public float ChecksGone { get; init; } = 1.8f;

	public float MessageStart { get; init; } = 1.32f;

	public float MessageLock { get; init; } = 1.5f;

	public float LockFlash { get; init; } = 0.07f;

	public float LockBurst { get; init; } = 0.25f;

	public float LockShake { get; init; } = 0.12f;

	public float FoldStart { get; init; } = 1.9f;

	public float Duration { get; init; } = 2.2f;

	public float DownStart { get; init; } = 0.06f;

	public float DownDecoded { get; init; } = 0.28f;

	public float DownEnd { get; init; } = 0.8f;

	public float BarStart => FillTimes[0];

	public float BarFull => FillTimes[FillTimes.Length - 1];

	public float BarGone => BarFull + BarFlash;

	public float BarFill(float s)
	{
		if (s <= FillTimes[0])
		{
			return 0f;
		}
		for (int i = 1; i < FillTimes.Length; i++)
		{
			if (!(s > FillTimes[i]))
			{
				float t = (s - FillTimes[i - 1]) / Math.Max(0.0001f, FillTimes[i] - FillTimes[i - 1]);
				return FillValues[i - 1] + (FillValues[i] - FillValues[i - 1]) * Ease.Smoothstep(t);
			}
		}
		return 1f;
	}
}
