using System;
using System.Collections.Generic;

namespace ForgeUI;

public sealed class HudSequence
{
	private readonly struct Track
	{
		internal readonly float Start;

		internal readonly float Seconds;

		internal readonly Action<float> Set;

		internal readonly bool Smooth;

		internal Track(float start, float seconds, Action<float> set, bool smooth)
		{
			Start = start;
			Seconds = seconds;
			Set = set;
			Smooth = smooth;
		}
	}

	private readonly List<Track> _tracks = new List<Track>();

	private float _startedAt = float.NaN;

	private bool _backwards;

	public float Length { get; private set; }

	public bool Playing { get; private set; }

	public event Action? Finished;

	public HudSequence Add(float start, float seconds, Action<float> set, bool smooth = true)
	{
		if (set == null)
		{
			throw new ArgumentNullException("set");
		}
		if (!float.IsFinite(start) || start < 0f)
		{
			throw new ArgumentOutOfRangeException("start");
		}
		if (!float.IsFinite(seconds) || seconds < 0f)
		{
			throw new ArgumentOutOfRangeException("seconds");
		}
		_tracks.Add(new Track(start, seconds, set, smooth));
		Length = Math.Max(Length, start + seconds);
		return this;
	}

	public void Play(float now, bool backwards = false)
	{
		_startedAt = now;
		_backwards = backwards;
		Playing = true;
		Write(backwards ? Length : 0f);
	}

	public void Tick(float now)
	{
		if (Playing)
		{
			float num = Math.Max(0f, now - _startedAt);
			if (num >= Length)
			{
				Skip();
			}
			else
			{
				Write(_backwards ? (Length - num) : num);
			}
		}
	}

	public void Skip()
	{
		if (Playing)
		{
			Playing = false;
			Write(_backwards ? (-1f) : (Length + 1f));
			this.Finished?.Invoke();
		}
	}

	public static float Progress(float t, float start, float seconds, bool smooth)
	{
		if (t <= start)
		{
			if (!(seconds <= 0f) || !(t >= start))
			{
				return 0f;
			}
			return 1f;
		}
		if (seconds <= 0f || t >= start + seconds)
		{
			return 1f;
		}
		float num = (t - start) / seconds;
		if (!smooth)
		{
			return num;
		}
		return Ease.OutCubic(num);
	}

	private void Write(float t)
	{
		foreach (Track track in _tracks)
		{
			track.Set(Progress(t, track.Start, track.Seconds, track.Smooth));
		}
	}
}
