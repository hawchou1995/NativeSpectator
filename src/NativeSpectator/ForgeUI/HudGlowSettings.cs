using System;

namespace ForgeUI;

public sealed class HudGlowSettings
{
	public bool Enabled { get; set; } = true;

	public float Radius { get; set; } = 5f;

	public float Strength { get; set; } = 0.55f;

	public float Effective(float playerScale)
	{
		if (!Enabled || !(Radius > 0f))
		{
			return 0f;
		}
		return Math.Clamp(Strength, 0f, 1f) * Math.Max(0f, playerScale);
	}
}
