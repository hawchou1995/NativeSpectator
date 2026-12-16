using UnityEngine;

namespace ForgeUI;

public sealed class HitFeedbackStyle
{
	public bool Numbers { get; init; } = true;

	public bool HitMarker { get; init; } = true;

	public bool KillMark { get; init; } = true;

	public bool KillConfirm { get; init; } = true;

	public bool LocalHits { get; init; } = true;

	public int MaxNumbers { get; init; } = 8;

	public float NumberPx { get; init; } = 15f;

	public float Rise { get; init; } = 26f;

	public float NumberSeconds { get; init; } = 0.8f;

	public float MergeSeconds { get; init; } = 0.45f;

	public Color NumberColour { get; init; } = UIKitColors.Cockpit;

	public Color CriticalColour { get; init; } = UIKitColors.Amber;

	public Color KillColour { get; init; } = UIKitColors.Red;

	public Color MarkerColour { get; init; } = UIKitColors.Bright;

	internal string? Problem()
	{
		if (MaxNumbers < 1 || MaxNumbers > 32)
		{
			return "MaxNumbers must be 1.." + 32;
		}
		if (!(NumberPx >= 8f) || !(NumberPx <= 48f))
		{
			return "NumberPx must be 8..48";
		}
		if (!(Rise >= 0f) || !(Rise <= 200f))
		{
			return "Rise must be 0..200";
		}
		if (!(NumberSeconds >= 0.2f) || !(NumberSeconds <= 5f))
		{
			return "NumberSeconds must be 0.2..5 seconds";
		}
		if (!(MergeSeconds >= 0f) || !(MergeSeconds <= 2f))
		{
			return "MergeSeconds must be 0..2 seconds";
		}
		return null;
	}
}
