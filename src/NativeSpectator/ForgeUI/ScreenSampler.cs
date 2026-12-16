using System;

namespace ForgeUI;

internal sealed class ScreenSampler
{
	public const int Samples = 12;

	private readonly float[] _cx = new float[12];

	private readonly float[] _cy = new float[12];

	private readonly float[] _hw = new float[12];

	private readonly float[] _hh = new float[12];

	private readonly float[] _sort = new float[12];

	private int _count;

	private ScreenKey _key;

	private bool _keyed;

	public ScreenSample Settled { get; private set; }

	public bool Ready { get; private set; }

	public int Version { get; private set; }

	public bool Sampling => _count < 12;

	public bool Add(in ScreenKey key, ScreenSample? sample)
	{
		if (!_keyed || !key.Same(in _key))
		{
			_key = key;
			_keyed = true;
			_count = 0;
		}
		if (Sampling && sample.HasValue)
		{
			ScreenSample valueOrDefault = sample.GetValueOrDefault();
			if (valueOrDefault.Usable)
			{
				_cx[_count] = valueOrDefault.CentreX;
				_cy[_count] = valueOrDefault.CentreY;
				_hw[_count] = valueOrDefault.HalfWidth;
				_hh[_count] = valueOrDefault.HalfHeight;
				if (++_count < 12)
				{
					return false;
				}
				Settled = new ScreenSample(Median(_cx), Median(_cy), Median(_hw), Median(_hh));
				Ready = true;
				Version++;
				return true;
			}
		}
		return false;
	}

	public void Reset()
	{
		_count = 0;
		_keyed = false;
		Ready = false;
	}

	private float Median(float[] values)
	{
		Array.Copy(values, _sort, 12);
		Array.Sort(_sort);
		return (_sort[5] + _sort[6]) / 2f;
	}
}
