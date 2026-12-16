using System;

namespace ForgeUI;

internal static class WheelMath
{
	public static int Slot(float x, float y, int count, float deadZone)
	{
		if (count <= 0 || x * x + y * y <= deadZone * deadZone)
		{
			return -1;
		}
		float num = MathF.Atan2(x, y) * 57.29578f;
		if (num < 0f)
		{
			num += 360f;
		}
		float num2 = 360f / (float)count;
		return (int)MathF.Floor((num + num2 / 2f) / num2) % count;
	}

	public static (float X, float Y) Direction(int slot, int count)
	{
		float x = (float)slot * (float)Math.PI * 2f / (float)Math.Max(1, count);
		return (X: MathF.Sin(x), Y: MathF.Cos(x));
	}

	public static (float X, float Y) Clamp(float x, float y, float radius)
	{
		float num = MathF.Sqrt(x * x + y * y);
		if (num <= radius || num <= 0f)
		{
			return (X: x, Y: y);
		}
		return (X: x / num * radius, Y: y / num * radius);
	}

	public static float Approach(float value, float target, float dt, float seconds)
	{
		if (seconds <= 0f)
		{
			return target;
		}
		float num = dt / seconds;
		if (!(value < target))
		{
			return Math.Max(target, value - num);
		}
		return Math.Min(target, value + num);
	}
}
