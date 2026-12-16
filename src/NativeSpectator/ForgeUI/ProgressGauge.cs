using System;

namespace ForgeUI;

public sealed class ProgressGauge
{
	private readonly HoldTimer _hold = new HoldTimer(1f);

	private float _last;

	private float _doneAt;

	private bool _running;

	private bool _done;

	public ProgressMode Mode { get; private set; }

	public float Fill { get; private set; }

	public float Seconds { get; private set; } = -1f;

	public float DoneAge { get; private set; } = -1f;

	public bool Running => _running;

	public bool Visible { get; private set; }

	public float HoldSeconds
	{
		get
		{
			return _hold.Seconds;
		}
		set
		{
			_hold.Seconds = Math.Max(0.01f, value);
		}
	}

	public float Held
	{
		get
		{
			if (Mode != ProgressMode.Hold)
			{
				return 0f;
			}
			return _hold.Progress;
		}
	}

	public float Sweep
	{
		get
		{
			if (_running)
			{
				if (Mode != 0)
				{
					return 1f - Fill;
				}
				return Fill;
			}
			return 0f;
		}
	}

	public int PieStep => CooldownMath.PieStep(Sweep);

	public string Text
	{
		get
		{
			if (_running)
			{
				if (Mode != ProgressMode.Cooldown)
				{
					return NumberText.Percent((int)MathF.Floor(Fill * 100f));
				}
				return NumberText.Left(Seconds);
			}
			return "";
		}
	}

	public void Fraction(float fraction, float now)
	{
		Mode = ProgressMode.Fraction;
		Seconds = -1f;
		if (fraction >= 0f && fraction < 1f)
		{
			Run(fraction);
		}
		else
		{
			Stop(fraction >= 1f || _last >= 0.9f, now);
		}
	}

	public void Cooldown(float remaining, float total, float now)
	{
		Mode = ProgressMode.Cooldown;
		if (remaining > 0f)
		{
			Run(1f - CooldownMath.Remaining01(remaining, total));
			Seconds = remaining;
		}
		else
		{
			Seconds = -1f;
			Stop(complete: true, now);
		}
	}

	public bool Hold(bool down, float dt, float now)
	{
		Mode = ProgressMode.Hold;
		Seconds = -1f;
		bool num = _hold.Update(down, dt);
		float progress = _hold.Progress;
		if (num)
		{
			Run(1f);
			Stop(complete: true, now);
			return true;
		}
		if (progress > 0f && !_hold.Completed)
		{
			Run(progress);
		}
		else if (_running)
		{
			Stop(complete: false, now);
		}
		else
		{
			Settle(now);
		}
		return false;
	}

	public void Reset()
	{
		_hold.Reset();
		_running = (_done = false);
		_last = 0f;
		Fill = 0f;
		Seconds = -1f;
		DoneAge = -1f;
		Visible = false;
	}

	private void Run(float fill)
	{
		_running = true;
		_done = false;
		_last = fill;
		Fill = Ease.Clamp01(fill);
		DoneAge = -1f;
		Visible = true;
	}

	private void Stop(bool complete, float now)
	{
		if (_running)
		{
			_running = false;
			_done = complete;
			if (complete)
			{
				_doneAt = now;
			}
		}
		Settle(now);
	}

	private void Settle(float now)
	{
		if (_done)
		{
			Fill = 1f;
			DoneAge = now - _doneAt;
			Visible = ProgressBar.Visible(DoneAge);
			if (!Visible)
			{
				_done = false;
			}
		}
		else
		{
			Visible = false;
			Fill = 0f;
			DoneAge = -1f;
		}
	}
}
