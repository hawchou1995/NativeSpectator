namespace ForgeVisual;

internal static class ForgeCatalog
{
	internal const string SoftDot = "soft-dot";

	internal const string SoftLine = "soft-line";

	internal static readonly (string Item, string Summary)[] Sprites = new(string, string)[2]
	{
		("soft-dot", "A round soft-edged dot: glows, sparks, smoke puffs and light spots; tinted and sized per use."),
		("soft-line", "A soft-edged streak across its length: tracers, beams and trails; tinted and sized per use.")
	};
}
