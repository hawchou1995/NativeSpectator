using System;

namespace ForgeUI;

internal sealed class ScreenEffectBook
{
	public const int Capacity = 64;

	public const int Channels = 5;

	public const float MaxBlur1080 = 6f;

	public const float MaxSplit1080 = 8f;

	public const float Off = 0.002f;

	private readonly bool[] _used = new bool[64];

	private readonly bool[] _ended = new bool[64];

	private readonly ScreenChannel[] _channel = new ScreenChannel[64];

	private readonly int[] _priority = new int[64];

	private readonly int[] _generation = new int[64];

	private readonly float[] _strength = new float[64];

	private readonly float[] _r = new float[64];

	private readonly float[] _g = new float[64];

	private readonly float[] _b = new float[64];

	private readonly float[] _a = new float[64];

	private readonly float[] _start = new float[64];

	private readonly float[] _hold = new float[64];

	private readonly float[] _fadeIn = new float[64];

	private readonly float[] _fadeOut = new float[64];

	private readonly float[] _endAt = new float[64];

	private readonly float[] _endLevel = new float[64];

	private readonly float[] _rate = new float[64];

	private readonly float[] _mergedStrength = new float[5];

	private readonly float[] _mr = new float[5];

	private readonly float[] _mg = new float[5];

	private readonly float[] _mb = new float[5];

	private readonly float[] _ma = new float[5];

	private readonly float[] _mRate = new float[5];

	private readonly int[] _topPriority = new int[5];

	public int Count { get; private set; }

	public static string? Problem(ScreenChannel channel, float strength, float r, float g, float b, float a, float seconds, float fadeIn, float fadeOut, float rate)
	{
		if ((int)channel >= 5)
		{
			int num = (int)channel;
			return "unknown channel " + num;
		}
		if (!float.IsFinite(strength) || strength < 0f)
		{
			return "strength must be 0 or more";
		}
		if (!float.IsFinite(r) || !float.IsFinite(g) || !float.IsFinite(b) || !float.IsFinite(a) || r < 0f || g < 0f || b < 0f || a < 0f || a > 1f)
		{
			return "the colour must be finite, not negative, with alpha 0..1";
		}
		if (!float.IsFinite(seconds) || seconds < 0f)
		{
			return "seconds must be 0 (held until withdrawn) or more";
		}
		if (!float.IsFinite(fadeIn) || fadeIn < 0f || !float.IsFinite(fadeOut) || fadeOut < 0f)
		{
			return "fades must be 0 or more seconds";
		}
		if (!float.IsFinite(rate) || rate < 0f)
		{
			return "the pulse rate must be 0 or more per second";
		}
		return null;
	}

	public int Push(ScreenChannel channel, float strength, float r, float g, float b, float a, float seconds, float fadeIn, float fadeOut, int priority, float rate, float now)
	{
		int num = -1;
		for (int i = 0; i < 64; i++)
		{
			if (!_used[i])
			{
				num = i;
				break;
			}
		}
		if (num < 0)
		{
			return -1;
		}
		_used[num] = true;
		_ended[num] = false;
		_channel[num] = channel;
		_strength[num] = Math.Min(strength, 1f);
		_r[num] = r;
		_g[num] = g;
		_b[num] = b;
		_a[num] = a;
		_start[num] = now;
		_hold[num] = ((seconds > 0f) ? seconds : float.PositiveInfinity);
		_fadeIn[num] = fadeIn;
		_fadeOut[num] = fadeOut;
		_priority[num] = priority;
		_rate[num] = rate;
		Count++;
		return num;
	}

	public int Generation(int slot)
	{
		if ((uint)slot >= 64u)
		{
			return -1;
		}
		return _generation[slot];
	}

	public bool Live(int slot, int generation)
	{
		if ((uint)slot < 64u && _used[slot])
		{
			return _generation[slot] == generation;
		}
		return false;
	}

	public bool Withdraw(int slot, int generation, float now)
	{
		if (!Live(slot, generation))
		{
			return false;
		}
		Settle(slot, now);
		if (_ended[slot])
		{
			return false;
		}
		End(slot, now, Rise(slot, now));
		return true;
	}

	public bool Drop(int slot, int generation)
	{
		if (!Live(slot, generation))
		{
			return false;
		}
		Free(slot);
		return true;
	}

	public bool Set(int slot, int generation, float strength, float r, float g, float b, float a)
	{
		if (!Live(slot, generation) || _ended[slot])
		{
			return false;
		}
		if (!float.IsFinite(strength) || strength < 0f)
		{
			return false;
		}
		_strength[slot] = Math.Min(strength, 1f);
		_r[slot] = r;
		_g[slot] = g;
		_b[slot] = b;
		_a[slot] = a;
		return true;
	}

	public float Level(int slot, float now)
	{
		if ((uint)slot >= 64u || !_used[slot])
		{
			return 0f;
		}
		Settle(slot, now);
		if (!_ended[slot])
		{
			return Rise(slot, now);
		}
		float num = _fadeOut[slot];
		float num2 = now - _endAt[slot];
		if (num <= 0f)
		{
			if (!(num2 < 0f))
			{
				return 0f;
			}
			return _endLevel[slot];
		}
		return _endLevel[slot] * (1f - Ease.Clamp01(num2 / num));
	}

	public bool Evaluate(float now)
	{
		for (int i = 0; i < 5; i++)
		{
			_mergedStrength[i] = (_mr[i] = (_mg[i] = (_mb[i] = (_ma[i] = (_mRate[i] = 0f)))));
			_topPriority[i] = int.MinValue;
		}
		for (int j = 0; j < 64; j++)
		{
			if (!_used[j])
			{
				continue;
			}
			float num = Level(j, now);
			if (_ended[j] && num <= 0f && now - _endAt[j] >= _fadeOut[j])
			{
				Free(j);
			}
			else if (!(num <= 0f))
			{
				int num2 = (int)_channel[j];
				if (_priority[j] > _topPriority[num2])
				{
					_topPriority[num2] = _priority[j];
				}
			}
		}
		Span<float> span = stackalloc float[5];
		for (int k = 0; k < 64; k++)
		{
			if (!_used[k])
			{
				continue;
			}
			int num3 = (int)_channel[k];
			if (_priority[k] != _topPriority[num3])
			{
				continue;
			}
			float num4 = Level(k, now);
			if (!(num4 <= 0f))
			{
				_mr[num3] += _r[k] * num4;
				_mg[num3] += _g[k] * num4;
				_mb[num3] += _b[k] * num4;
				_ma[num3] += _a[k] * num4;
				span[num3] += num4;
				if (num4 > _mergedStrength[num3])
				{
					_mergedStrength[num3] = num4;
					_mRate[num3] = _rate[k];
				}
			}
		}
		bool result = false;
		for (int l = 0; l < 5; l++)
		{
			if (!(span[l] <= 0f))
			{
				_mr[l] /= span[l];
				_mg[l] /= span[l];
				_mb[l] /= span[l];
				_ma[l] /= span[l];
				if (_mergedStrength[l] >= 0.002f)
				{
					result = true;
				}
			}
		}
		return result;
	}

	public float Strength(ScreenChannel channel)
	{
		return _mergedStrength[(uint)channel];
	}

	public float R(ScreenChannel channel)
	{
		return _mr[(uint)channel];
	}

	public float G(ScreenChannel channel)
	{
		return _mg[(uint)channel];
	}

	public float B(ScreenChannel channel)
	{
		return _mb[(uint)channel];
	}

	public float A(ScreenChannel channel)
	{
		return _ma[(uint)channel];
	}

	public float Rate(ScreenChannel channel)
	{
		return _mRate[(uint)channel];
	}

	public static float Pulse(float rate, float now)
	{
		if (!(rate <= 0f))
		{
			return 0.6f + 0.4f * Ease.Pulse(now, rate);
		}
		return 1f;
	}

	public void Clear()
	{
		for (int i = 0; i < 64; i++)
		{
			if (_used[i])
			{
				Free(i);
			}
		}
	}

	private float Rise(int slot, float now)
	{
		float num = _fadeIn[slot];
		float num2 = now - _start[slot];
		return _strength[slot] * ((num <= 0f) ? 1f : Ease.Clamp01(num2 / num));
	}

	private void Settle(int slot, float now)
	{
		if (!_ended[slot])
		{
			float num = _start[slot] + _hold[slot];
			if (now >= num)
			{
				End(slot, num, Rise(slot, num));
			}
		}
	}

	private void End(int slot, float at, float level)
	{
		_ended[slot] = true;
		_endAt[slot] = at;
		_endLevel[slot] = level;
	}

	private void Free(int slot)
	{
		_used[slot] = false;
		_generation[slot]++;
		Count--;
	}
}
