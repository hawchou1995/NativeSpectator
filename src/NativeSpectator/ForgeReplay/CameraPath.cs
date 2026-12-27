using System;
using System.Collections.Generic;
using HawReplayUI;

namespace ForgeReplay;

internal sealed class CameraPath
{
	internal const float LeastSeconds = 1f;

	internal List<PathKey> Keys { get; } = new List<PathKey>();

	internal float Seconds { get; private set; }

	internal void Add(float x, float y, float z, float yaw, float pitch, float speed)
	{
		float num = 0f;
		if (Keys.Count > 0)
		{
			List<PathKey> keys = Keys;
			PathKey pathKey = keys[keys.Count - 1];
			yaw = pathKey.Yaw + ((yaw - pathKey.Yaw) % 360f + 540f) % 360f - 180f;
			float num2 = x - pathKey.X;
			float num3 = y - pathKey.Y;
			float num4 = z - pathKey.Z;
			num = MathF.Max(1f, MathF.Sqrt(num2 * num2 + num3 * num3 + num4 * num4) / MathF.Max(speed, 0.1f));
		}
		Keys.Add(new PathKey(x, y, z, yaw, pitch, num));
		Seconds += num;
	}

	internal void Clear()
	{
		Keys.Clear();
		Seconds = 0f;
	}

	internal bool Sample(float at, out float x, out float y, out float z, out float yaw, out float pitch)
	{
		x = (y = (z = (yaw = (pitch = 0f))));
		if (Keys.Count < 2 || Seconds <= 0f)
		{
			return false;
		}
		float num = Ease.Smoothstep(Math.Clamp(at / Seconds, 0f, 1f)) * Seconds;
		int i;
		for (i = 1; i < Keys.Count - 1 && num > Keys[i].Seconds; i++)
		{
			num -= Keys[i].Seconds;
		}
		float t = Math.Clamp(num / Keys[i].Seconds, 0f, 1f);
		PathKey pathKey = Keys[Math.Max(0, i - 2)];
		PathKey pathKey2 = Keys[i - 1];
		PathKey pathKey3 = Keys[i];
		PathKey pathKey4 = Keys[Math.Min(Keys.Count - 1, i + 1)];
		x = Curve(pathKey.X, pathKey2.X, pathKey3.X, pathKey4.X, t);
		y = Curve(pathKey.Y, pathKey2.Y, pathKey3.Y, pathKey4.Y, t);
		z = Curve(pathKey.Z, pathKey2.Z, pathKey3.Z, pathKey4.Z, t);
		yaw = Curve(pathKey.Yaw, pathKey2.Yaw, pathKey3.Yaw, pathKey4.Yaw, t);
		pitch = Curve(pathKey.Pitch, pathKey2.Pitch, pathKey3.Pitch, pathKey4.Pitch, t);
		return true;
	}

	private static float Curve(float p0, float p1, float p2, float p3, float t)
	{
		return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t);
	}
}
