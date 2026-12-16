using System;

namespace ForgeUI;

internal static class Bearing
{
	public static float Relative(float forwardX, float forwardZ, float toX, float toZ)
	{
		if (forwardX * forwardX + forwardZ * forwardZ < 1E-12f || toX * toX + toZ * toZ < 1E-12f)
		{
			return float.NaN;
		}
		float num = MathF.Atan2(forwardX, forwardZ);
		return Wrap((MathF.Atan2(toX, toZ) - num) * 180f / (float)Math.PI);
	}

	public static float Wrap(float degrees)
	{
		if (!float.IsFinite(degrees))
		{
			return degrees;
		}
		degrees %= 360f;
		if (degrees > 180f)
		{
			degrees -= 360f;
		}
		else if (degrees <= -180f)
		{
			degrees += 360f;
		}
		return degrees;
	}

	public static float HalfHorizontalFov(float verticalFov, float aspect)
	{
		return MathF.Atan(MathF.Tan(Math.Clamp(verticalFov, 1f, 179f) * 0.5f * (float)Math.PI / 180f) * Math.Max(0.1f, aspect)) * 180f / (float)Math.PI;
	}

	public static bool InView(float azimuth, float halfFov)
	{
		return Between(azimuth, 0f) <= halfFov;
	}

	public static float Between(float a, float b)
	{
		return MathF.Abs(Wrap(a - b));
	}

	public static (float U, float V, float Normal) EdgePoint(float azimuth, float aspect)
	{
		aspect = Math.Max(0.1f, aspect);
		float x = azimuth * (float)Math.PI / 180f;
		float num = MathF.Sin(x);
		float num2 = MathF.Cos(x);
		float num3 = aspect / 2f;
		float num4 = ((MathF.Abs(num) < 1E-06f) ? float.MaxValue : (num3 / MathF.Abs(num)));
		float num5 = ((MathF.Abs(num2) < 1E-06f) ? float.MaxValue : (0.5f / MathF.Abs(num2)));
		float num6;
		float num7;
		float item;
		if (num4 < num5)
		{
			num6 = (float)MathF.Sign(num) * num3;
			num7 = num2 * num4;
			item = ((num > 0f) ? 180f : 0f);
		}
		else
		{
			num6 = num * num5;
			num7 = (float)MathF.Sign(num2) * 0.5f;
			item = ((num2 > 0f) ? 270f : 90f);
		}
		return (U: num6 / aspect + 0.5f, V: num7 + 0.5f, Normal: item);
	}

	public static (float X, float Y, bool Inside) ArcPoint(float azimuth, float radius, float span)
	{
		span = Math.Clamp(span, 0f, 360f);
		float num = span / 2f;
		float num2 = Wrap(azimuth);
		bool flag = span >= 360f || MathF.Abs(num2) <= num;
		if (!flag)
		{
			num2 = (float)MathF.Sign(num2) * num;
		}
		float x = num2 * (float)Math.PI / 180f;
		return (X: MathF.Sin(x) * radius, Y: MathF.Cos(x) * radius, Inside: flag);
	}

	public static int Quadrant(float azimuth)
	{
		float num = Wrap(azimuth);
		if (float.IsNaN(num))
		{
			return 0;
		}
		float num2 = MathF.Abs(num);
		if (num2 <= 45f)
		{
			return 0;
		}
		if (num2 >= 135f)
		{
			return 1;
		}
		if (!(num < 0f))
		{
			return 3;
		}
		return 2;
	}
}
