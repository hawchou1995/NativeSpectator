namespace ForgeUI;

public sealed class BootMessageLook
{
	public HudColour Accent { get; init; } = new HudColour(0.8f, 0.94f, 1f, 1f);

	public HudColour Bright { get; init; } = new HudColour(0.957f, 0.965f, 0.957f, 1f);

	public HudColour White { get; init; } = new HudColour(1f, 1f, 1f, 1f);

	public HudColour SplitLeft { get; init; } = new HudColour(1f, 0.29f, 0.23f, 1f);

	public HudColour SplitRight { get; init; } = new HudColour(0.25f, 0.85f, 1f, 1f);

	public HudColour Stall { get; init; } = new HudColour(1f, 0.56f, 0.17f, 1f);

	public HudColour Backing { get; init; } = new HudColour(0.016f, 0.03f, 0.047f, 0.62f);

	public HudColour Down { get; init; } = new HudColour(1f, 0.25f, 0.2f, 1f);

	public float MessagePx { get; init; } = 50f;

	public float HeaderPx { get; init; } = 16f;

	public float CheckPx { get; init; } = 16f;

	public float CheckRow { get; init; } = 20f;

	public float BarWidth { get; init; } = 420f;

	public int Cells { get; init; } = 24;

	public float CellHeight { get; init; } = 6f;

	public float CellGap { get; init; } = 3f;

	public float HeaderY { get; init; } = 18f;

	public float CheckBase { get; init; } = 44f;

	public float LineY { get; init; }

	public float DownPx { get; init; } = 64f;

	public HudColour? Status { get; init; }

	public float MessageLift { get; init; }

	public HudBox? Keepout { get; init; }

	public float KeepoutGap { get; init; } = 12f;

	public float OriginRise { get; init; } = 150f;

	public float Width { get; init; } = 500f;

	public float Height { get; init; } = 320f;

}
