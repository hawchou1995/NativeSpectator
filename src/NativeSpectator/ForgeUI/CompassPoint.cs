namespace ForgeUI;

public readonly struct CompassPoint
{
	public CompassPointKind Kind { get; }

	public float Azimuth { get; }

	public float Distance { get; }

	public int Slot { get; }

	public bool PlayerColour { get; }

	public bool Mod { get; }

	public float R { get; }

	public float G { get; }

	public float B { get; }

	public CompassPoint(CompassPointKind kind, float azimuth, float distance, int slot, bool playerColour, float r, float g, float b, bool mod = false)
	{
		Kind = kind;
		Azimuth = azimuth;
		Distance = distance;
		Slot = slot;
		PlayerColour = playerColour;
		R = r;
		G = g;
		B = b;
		Mod = mod;
	}
}
