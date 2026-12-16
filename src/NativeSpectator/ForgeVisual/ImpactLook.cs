using UnityEngine;

namespace ForgeVisual;

public sealed class ImpactLook
{
	public FxHandle? Fx { get; set; }

	public float FxSize { get; set; } = float.NaN;

	public ModelHandle? Model { get; set; }

	public float ModelScale { get; set; } = 1f;

	public PointLightSpec? Light { get; set; }

	public float LightLift { get; set; }

	public SpriteSheet? Decal { get; set; }

	public float DecalSize { get; set; } = 0.3f;

	public float DecalLife { get; set; } = 20f;

	public float DecalFade { get; set; } = 4f;

	public Color DecalColour { get; set; } = Color.white;

	public ShakeSpec? Shake { get; set; }
}
