using System;

namespace ForgeAudio;

internal static class DuckPolicy
{
	internal const float DownRate = 25f;

	internal const float UpRate = 6f;

	internal static float Factor(float decibels)
	{
		return MathF.Pow(10f, (0f - decibels) / 20f);
	}

	internal static float Target(ReadOnlySpan<DuckSource> duckers, int index, AudioCategory category)
	{
		int num = AudioCategories.Bit(category);
		float num2 = 1f;
		ReadOnlySpan<DuckSource> readOnlySpan = duckers;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			DuckSource duckSource = readOnlySpan[i];
			if (duckSource.Index != index && (duckSource.Mask & num) != 0 && duckSource.Factor < num2)
			{
				num2 = duckSource.Factor;
			}
		}
		return num2;
	}

	internal static float Step(float current, float target, float dt)
	{
		return current + (target - current) * (1f - MathF.Exp((0f - dt) * ((target < current) ? 25f : 6f)));
	}
}
