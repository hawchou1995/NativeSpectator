using UnityEngine;

namespace ForgeVisual;

public sealed class FxOptions
{
	public float DefaultSize { get; set; } = float.NaN;

	public float BaseScale { get; set; } = 1f;

	public bool Line { get; set; }

	public float HoldSeconds { get; set; }

	public int Copies { get; set; } = 16;

	public float Seconds { get; set; }

	public bool AxisUp { get; set; }

	public Vector3 Centre { get; set; }

	public float Spacing { get; set; }

	public string? LaserHead { get; set; }

	public string[]? LaserBodies { get; set; }

	public float LaserTile { get; set; }

	public float EndFade { get; set; }

	public float Linger { get; set; } = 8f;

	public PointLightSpec? Light { get; set; }

	public float LightDelay { get; set; }

	public Bounds? Body { get; set; }

	public bool? AlwaysDraw { get; set; }

	public float CullDistance { get; set; }
}
