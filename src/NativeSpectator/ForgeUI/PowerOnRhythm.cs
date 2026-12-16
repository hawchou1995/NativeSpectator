using System;

namespace ForgeUI;

public sealed class PowerOnRhythm
{
	public float[] Starts { get; init; } = Array.Empty<float>();

	public float ShiftSeconds { get; init; } = 0.26f;

	public float SeamHold { get; init; } = 0.06f;

	public float SeamFade { get; init; } = 0.1f;

	public float DownStep { get; init; } = 0.055f;

	public float DownShiftSeconds { get; init; } = 0.14f;

	public float DownClearStart { get; init; } = 1f;

	public float DownClear { get; init; } = 0.2f;

}
