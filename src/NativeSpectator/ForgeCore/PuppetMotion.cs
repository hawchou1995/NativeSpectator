using System;

namespace ForgeCore;

public static class PuppetMotion
{
	public static (float X, float Z) Velocity(float fromX, float fromZ, float toX, float toZ, float seconds)
	{
		if (!(seconds > 0f))
		{
			return (X: 0f, Z: 0f);
		}
		return (X: (toX - fromX) / seconds, Z: (toZ - fromZ) / seconds);
	}

	public static void Local(float vx, float vz, float fx, float fz, out float forward, out float right)
	{
		float num = MathF.Sqrt(fx * fx + fz * fz);
		if (num < 1E-06f)
		{
			forward = (right = 0f);
			return;
		}
		fx /= num;
		fz /= num;
		forward = vx * fx + vz * fz;
		right = vx * fz - vz * fx;
	}
}
