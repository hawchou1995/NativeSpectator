namespace ForgeVisual;

internal static class FxCulling
{
	public const float LargeReach = 10f;

	internal const int PerFrame = 24;

	internal const int PrefabVisits = 32;

	public static bool Enabled { get; set; } = true;

	public static float Distance { get; set; } = 70f;

}
