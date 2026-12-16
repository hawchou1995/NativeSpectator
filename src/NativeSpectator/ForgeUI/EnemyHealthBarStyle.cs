namespace ForgeUI;

public sealed class EnemyHealthBarStyle
{
	public bool Bars { get; init; } = true;

	public int MaxBars { get; init; } = 6;

	public float Linger { get; init; } = 3f;

	public float Range { get; init; } = 45f;

	internal string? Problem()
	{
		if (MaxBars < 1 || MaxBars > 12)
		{
			return "MaxBars must be 1.." + 12;
		}
		if (!(Linger >= 0.5f) || !(Linger <= 30f))
		{
			return "Linger must be 0.5..30 seconds";
		}
		if (!(Range >= 5f) || !(Range <= 200f))
		{
			return "Range must be 5..200 metres";
		}
		return null;
	}
}
