using System;

namespace ForgeReplay;

internal sealed class PlaybackClock
{
	internal static readonly float[] Speeds = new float[6] { 0.25f, 0.5f, 1f, 2f, 4f, 8f };

	internal const uint StepMs = 33u;

	private double _position;

	private readonly bool _followGrowingFile;

	private bool _waitingAtEnd;

	internal bool Playing { get; private set; }

	internal float Speed { get; private set; } = 1f;

	internal uint DurationMs { get; private set; }

	internal uint PositionMs => (uint)Math.Min(_position, DurationMs);

	internal bool AtEnd => PositionMs >= DurationMs;

	internal PlaybackClock(uint durationMs, bool followGrowingFile = false)
	{
		DurationMs = durationMs;
		_followGrowingFile = followGrowingFile;
	}

	internal void Extend(uint durationMs)
	{
		DurationMs = Math.Max(durationMs, DurationMs);
		if (_waitingAtEnd && !AtEnd)
		{
			Play();
		}
	}

	internal void Play()
	{
		Playing = !AtEnd;
		_waitingAtEnd = _followGrowingFile && AtEnd;
	}

	internal void Pause()
	{
		Playing = false;
		_waitingAtEnd = false;
	}

	internal void Toggle()
	{
		if (Playing || _waitingAtEnd)
		{
			Pause();
		}
		else
		{
			Play();
		}
	}

	internal void ChangeSpeed(int notches)
	{
		int num = Array.IndexOf(Speeds, Speed);
		Speed = Speeds[Math.Clamp(num + notches, 0, Speeds.Length - 1)];
	}

	internal void Advance(float realSeconds)
	{
		if (Playing)
		{
			_position += (double)realSeconds * 1000.0 * (double)Speed;
			if (_position >= (double)DurationMs)
			{
				_position = DurationMs;
				Playing = false;
				_waitingAtEnd = _followGrowingFile;
			}
		}
	}

	internal void Seek(uint ms)
	{
		_position = Math.Min(ms, DurationMs);
	}

	internal void Step(int direction)
	{
		Pause();
		_position = ((direction < 0) ? Math.Max(0.0, _position - 33.0) : Math.Min(DurationMs, _position + 33.0));
	}

	internal static SoundTier Tier(float speed)
	{
		if (!(speed <= 2f))
		{
			if (!(speed <= 4f))
			{
				return SoundTier.Mute;
			}
			return SoundTier.KeyOnly;
		}
		return SoundTier.All;
	}
}
