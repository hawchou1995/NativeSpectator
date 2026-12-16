using System;

namespace ForgeUI;

internal sealed class EdgeFlashes
{
	public const int Slots = 6;

	public const float MergeDegrees = 25f;

	public const float Rise = 0.06f;

	private readonly float[] _azimuth = new float[6];

	private readonly float[] _strength = new float[6];

	private readonly float[] _start = new float[6];

	private readonly float[] _length = new float[6];

	private readonly bool[] _used = new bool[6];

	public float Seconds { get; set; } = 0.7f;

	public void Hit(float azimuth, float strength, float now)
	{
		if (!float.IsFinite(azimuth) || !(strength > 0f))
		{
			return;
		}
		strength = Math.Min(1f, strength);
		azimuth = Bearing.Wrap(azimuth);
		int num = -1;
		for (int i = 0; i < 6; i++)
		{
			if (Live(i, now) && Bearing.Between(_azimuth[i], azimuth) <= 25f)
			{
				num = i;
				break;
			}
		}
		if (num >= 0)
		{
			float num2 = Level(num, now);
			_strength[num] = Math.Max(num2, strength);
			_azimuth[num] = ((strength >= num2) ? azimuth : _azimuth[num]);
		}
		else
		{
			float num3 = float.MaxValue;
			for (int j = 0; j < 6; j++)
			{
				if (!Live(j, now))
				{
					num = j;
					break;
				}
				float num4 = Level(j, now);
				if (num4 < num3)
				{
					num3 = num4;
					num = j;
				}
			}
			_azimuth[num] = azimuth;
			_strength[num] = strength;
		}
		_used[num] = true;
		_start[num] = now;
		_length[num] = Seconds * (0.4f + 0.6f * _strength[num]);
	}

	public void Clear()
	{
		for (int i = 0; i < 6; i++)
		{
			_used[i] = false;
		}
	}

	public bool Live(int i, float now)
	{
		if (_used[i])
		{
			return now - _start[i] < _length[i];
		}
		return false;
	}

	public float Level(int i, float now)
	{
		if (!Live(i, now))
		{
			return 0f;
		}
		float num = now - _start[i];
		float t = ((num < 0.06f) ? (num / 0.06f) : (1f - Ease.InCubic((num - 0.06f) / Math.Max(0.001f, _length[i] - 0.06f))));
		return _strength[i] * Ease.Clamp01(t);
	}

	public float Azimuth(int i)
	{
		return _azimuth[i];
	}

	public bool Any(float now)
	{
		for (int i = 0; i < 6; i++)
		{
			if (Live(i, now))
			{
				return true;
			}
		}
		return false;
	}
}
