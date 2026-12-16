using UnityEngine;

namespace ForgeVisual;

public sealed class TrailPuff
{
	public SpriteSheet? Sheet { get; set; }

	public ParticleChannel? Channel { get; set; }

	public float PerSecond { get; set; } = 14f;

	public float StopAt { get; set; } = 1f;

	public Vector3 Offset { get; set; }

	public float Spread { get; set; }

	public float LiftBySize { get; set; }

	public Vector3 Velocity { get; set; }

	public Vector3 VelocityJitter { get; set; }

	public float Size { get; set; } = 0.5f;

	public float SizeJitter { get; set; }

	public float SizeGrowth { get; set; }

	public float SizeEnd { get; set; } = 2f;

	public float Life { get; set; } = 1f;

	public float LifeJitter { get; set; }

	public Color Colour0 { get; set; } = Color.white;

	public Color Colour1 { get; set; } = new Color(1f, 1f, 1f, 0f);

	public float Drag { get; set; }

	public bool Flip { get; set; }

	public float Spin { get; set; }

	public int Priority { get; set; }
}
