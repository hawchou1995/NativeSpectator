using System;

namespace ForgeCore;

public sealed class DropTimingMetrics
{
	private long _last;

	private long _total;

	private long _maximum;

	private readonly long Frequency;

	public bool Active { get; private set; }

	public int Frames { get; private set; }

	public int Jobs { get; private set; }

	public double MeanFrameMs
	{
		get
		{
			if (Frames != 0)
			{
				return (double)_total * 1000.0 / (double)Frequency / (double)Frames;
			}
			return double.NaN;
		}
	}

	public double MaxFrameMs
	{
		get
		{
			if (Frames != 0)
			{
				return (double)_maximum * 1000.0 / (double)Frequency;
			}
			return double.NaN;
		}
	}

	public DropTimingMetrics(long frequency)
	{
		if (frequency <= 0)
		{
			throw new ArgumentOutOfRangeException("frequency");
		}
		Frequency = frequency;
	}

	public void Start(long now)
	{
		Active = true;
		_last = now;
		_total = (_maximum = 0L);
		int frames = (Jobs = 0);
		Frames = frames;
	}

	public void Reset()
	{
		Active = false;
		_last = (_total = (_maximum = 0L));
		int frames = (Jobs = 0);
		Frames = frames;
	}

	public void JobStarted()
	{
		if (Active)
		{
			Jobs++;
		}
	}

	public void Frame(long now)
	{
		if (Active)
		{
			long num = now - _last;
			if (num > 0)
			{
				_last = now;
				_total += num;
				_maximum = Math.Max(_maximum, num);
				Frames++;
			}
		}
	}

	public void Finish(long now)
	{
		Frame(now);
		Active = false;
	}
}
