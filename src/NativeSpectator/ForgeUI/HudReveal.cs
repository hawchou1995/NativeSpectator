using System;

namespace ForgeUI;

public static class HudReveal
{
	public const float Seconds = 0.42f;

	public const float TraceEnd = 0.14f;

	public const float SweepStart = 0.1f;

	public const float SweepEnd = 0.3f;

	public const float LockStart = 0.34f;

	public static bool Running(float age)
	{
		if (age >= 0f)
		{
			return age < 0.42f;
		}
		return false;
	}

	public static float Trace(float age)
	{
		return Ease.OutCubic(age / 0.14f);
	}

	public static float Sweep(float age)
	{
		return Ease.InOutCubic((age - 0.1f) / 0.20000002f);
	}

	public static float Lock(float age)
	{
		if (!(age < 0.34f))
		{
			return 1f - Ease.Clamp01((age - 0.34f) / 0.07999998f);
		}
		return 0f;
	}

	public static float Burst(float age)
	{
		if (!(age < 0.34f))
		{
			return Ease.OutCubic((age - 0.34f) / 0.07999998f);
		}
		return 0f;
	}

	public static void Extent(int flow, float size, out float low, out float high)
	{
		size = Math.Max(0f, size);
		if (flow > 0)
		{
			low = 0f;
			high = size;
		}
		else if (flow < 0)
		{
			low = 0f - size;
			high = 0f;
		}
		else
		{
			low = (0f - size) / 2f;
			high = size / 2f;
		}
	}

	public static float Front(int flow, float low, float high, float sweep, out float other)
	{
		sweep = Ease.Clamp01(sweep);
		if (flow > 0)
		{
			other = float.NaN;
			return low + (high - low) * sweep;
		}
		if (flow < 0)
		{
			other = float.NaN;
			return high - (high - low) * sweep;
		}
		float num = (low + high) / 2f;
		float num2 = (high - low) / 2f * sweep;
		other = num - num2;
		return num + num2;
	}

	public static float Passed(int flow, float low, float high, float sweep, float left, float right)
	{
		if (sweep >= 1f)
		{
			return 1f;
		}
		if (sweep <= 0f)
		{
			return 0f;
		}
		float num = right - left;
		float other;
		float num2 = Front(flow, low, high, sweep, out other);
		if (num <= 0.001f)
		{
			if (flow <= 0)
			{
				if (flow >= 0)
				{
					if (!(left <= num2) || !(left >= other))
					{
						return 0f;
					}
					return 1f;
				}
				if (!(left >= num2))
				{
					return 0f;
				}
				return 1f;
			}
			if (!(left <= num2))
			{
				return 0f;
			}
			return 1f;
		}
		if (flow > 0)
		{
			return Ease.Clamp01((num2 - left) / num);
		}
		if (flow < 0)
		{
			return Ease.Clamp01((right - num2) / num);
		}
		return Ease.Clamp01(Math.Max(0f, Math.Min(right, num2) - Math.Max(left, other)) / num);
	}
}
