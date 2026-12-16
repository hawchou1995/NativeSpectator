using System;

namespace ForgeUI;

internal static class HeartBeat
{
	public static int Shown(string? text, float bpm)
	{
		int num = 0;
		bool flag = false;
		if (text != null)
		{
			foreach (char c in text)
			{
				if (c < '0' || c > '9')
				{
					if (flag)
					{
						break;
					}
					continue;
				}
				flag = true;
				num = num * 10 + (c - 48);
				if (num > 999)
				{
					break;
				}
			}
		}
		if (flag)
		{
			return num;
		}
		if (!float.IsNaN(bpm) && !(bpm <= 0f))
		{
			return (int)MathF.Round(bpm);
		}
		return 0;
	}

	public static float Pulse(float radians)
	{
		if (!float.IsNaN(radians))
		{
			return (MathF.Sin(radians) + 1f) * 0.5f;
		}
		return 0f;
	}

	public static float Level(float bpm, int min, int max)
	{
		if (max <= min || float.IsNaN(bpm))
		{
			return 0f;
		}
		float num = (bpm - (float)min) / (float)(max - min);
		if (!(num < 0f))
		{
			if (!(num > 1f))
			{
				return num;
			}
			return 1f;
		}
		return 0f;
	}
}
