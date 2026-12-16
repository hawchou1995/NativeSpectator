using System;

namespace ForgeAudio;

internal struct OneShotProgress
{
	private double _phase;

	private double _lastDsp;

	private double _lastPosition;

	private double _lastProgress;

	private double _started;

	internal OneShotProgress(double position, double dsp, double now)
	{
		_phase = (_lastPosition = position);
		_lastDsp = dsp;
		_lastProgress = (_started = now);
	}

	internal OneShotState Update(double position, bool playing, double duration, float pitch, double dsp, double now)
	{
		double num = Math.Max(0.0, dsp - _lastDsp);
		_lastDsp = dsp;
		_phase = Math.Max(position, _phase + num * (double)pitch);
		if (num > 0.0 || position > _lastPosition)
		{
			_lastProgress = now;
		}
		_lastPosition = position;
		if (position >= duration || _phase >= duration + 0.25 || (!playing && now - _started >= 0.1))
		{
			return OneShotState.Completed;
		}
		if (!(now - _lastProgress >= 2.0))
		{
			return OneShotState.Playing;
		}
		return OneShotState.Stalled;
	}
}
