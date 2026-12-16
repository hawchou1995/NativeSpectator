namespace ForgeUI;

public readonly record struct HudColour(float R, float G, float B, float A)
{
	public HudColour Faded(float alpha)
	{
		return new HudColour(R, G, B, A * alpha);
	}

	public HudColour Mix(HudColour other, float t)
	{
		return new HudColour(R + (other.R - R) * t, G + (other.G - G) * t, B + (other.B - B) * t, A + (other.A - A) * t);
	}
}
