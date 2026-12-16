namespace ForgeVisual;

internal static class ShakeMath
{
	internal static float Setting(float configured)
	{
		if (!float.IsNaN(configured))
		{
			if (!(configured < 0f))
			{
				if (!(configured > 1f))
				{
					return configured;
				}
				return 1f;
			}
			return 0f;
		}
		return 1f;
	}

	internal static float Falloff(float distance, float inner, float range)
	{
		if (!(range > 0f) || !(distance < range))
		{
			return 0f;
		}
		if (distance <= inner)
		{
			return 1f;
		}
		return 1f - (distance - inner) / (range - inner);
	}
}
