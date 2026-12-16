using UnityEngine;

namespace ForgeVisual;

public readonly struct PointLightSpec
{
	public readonly Color Color;

	public readonly float Range;

	public readonly float Intensity;

	public readonly float Life;

	public readonly float Flicker;

	public readonly float Blink;

	public PointLightSpec(Color color, float range, float intensity, float life = 0f, float flicker = 0.1f)
	{
		Color = color;
		Range = range;
		Intensity = intensity;
		Life = life;
		Flicker = flicker;
		Blink = 0f;
	}

	public PointLightSpec(Color color, float range, float intensity, float life, float flicker, float blink)
		: this(color, range, intensity, life, flicker)
	{
		Blink = blink;
	}
}
