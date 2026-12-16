namespace ForgeVisual;

internal static class DecalMath
{
	internal static float Hold(float life, float fade)
	{
		if (!(life > 0f))
		{
			return 0f;
		}
		if (!(fade > 0f))
		{
			return 1f;
		}
		float num = 1f - fade / life;
		if (!(num < 0f))
		{
			return num;
		}
		return 0f;
	}
}
