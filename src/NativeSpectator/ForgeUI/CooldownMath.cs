using System;

namespace ForgeUI;

internal static class CooldownMath
{
	public const int PieSteps = 48;

	public static float Remaining01(float remaining, float total)
	{
		if (!(total > 0f))
		{
			return 0f;
		}
		return Ease.Clamp01(remaining / total);
	}

	public static int PieStep(float remaining01)
	{
		if (remaining01 <= 0f)
		{
			return 0;
		}
		return Math.Clamp((int)MathF.Ceiling(remaining01 * 48f - 0.0001f), 1, 48);
	}
}
