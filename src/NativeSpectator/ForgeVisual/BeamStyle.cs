namespace ForgeVisual;

public sealed class BeamStyle
{
	public float CoreWidth { get; set; } = 0.03f;

	public float CorePerMetre { get; set; } = 0.0014f;

	public float GlowWidth { get; set; } = 0.34f;

	public float CoreSharpness { get; set; } = 1.1f;

	public float GlowSharpness { get; set; } = 3.2f;

	public float CoreOpacity { get; set; } = 0.9f;

	public float GlowOpacity { get; set; } = 0.45f;

	public bool Column { get; set; } = true;

	public float FlareSize { get; set; }

	public bool FlareAtEnd { get; set; }

	public float FlareOpacity { get; set; } = 0.6f;

	public float FlareLift { get; set; }
}
