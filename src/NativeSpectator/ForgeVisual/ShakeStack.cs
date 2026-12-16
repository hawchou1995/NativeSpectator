using System;

namespace ForgeVisual;

internal sealed class ShakeStack
{
	private readonly float[] _start;

	private readonly float[] _seconds;

	private readonly float[] _amplitude;

	internal ShakeStack(int capacity)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity", "A stack holds at least one shake.");
		}
		_start = new float[capacity];
		_seconds = new float[capacity];
		_amplitude = new float[capacity];
	}

	internal float Live(float now)
	{
		float num = 0f;
		for (int i = 0; i < _amplitude.Length; i++)
		{
			num += Share(i, now);
		}
		return num;
	}

	internal float Admit(float now, float amplitude, float seconds, float cap)
	{
		if (!(amplitude > 0f) || !(seconds > 0f) || !(cap > 0f))
		{
			return 0f;
		}
		float num = cap - Live(now);
		if (num <= 0f)
		{
			return 0f;
		}
		float num2 = Math.Min(amplitude, num);
		int num3 = 0;
		float num4 = float.MaxValue;
		for (int i = 0; i < _amplitude.Length; i++)
		{
			float num5 = Share(i, now);
			if (num5 < num4)
			{
				num4 = num5;
				num3 = i;
			}
		}
		_start[num3] = now;
		_seconds[num3] = seconds;
		_amplitude[num3] = num2;
		return num2;
	}

	internal void Clear()
	{
		Array.Clear(_amplitude, 0, _amplitude.Length);
	}

	private float Share(int i, float now)
	{
		if (_amplitude[i] <= 0f)
		{
			return 0f;
		}
		float num = now - _start[i];
		if (num < 0f)
		{
			num = 0f;
		}
		if (!(num >= _seconds[i]))
		{
			return _amplitude[i] * (1f - num / _seconds[i]);
		}
		return 0f;
	}
}
