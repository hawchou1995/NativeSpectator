namespace ForgeUI;

internal static class HudFlow
{
	internal static (int X, int Y) Of(HudElement hud)
	{
		return HudRegions.Flow(hud.Region);
	}
}
