namespace ForgeUI;

internal static class InventoryAmmo
{
	public static int Shown(bool show, int value)
	{
		if (!show)
		{
			return -1;
		}
		return value;
	}

	public static float Shown(bool show, float value)
	{
		if (!show)
		{
			return -1f;
		}
		return value;
	}
}
