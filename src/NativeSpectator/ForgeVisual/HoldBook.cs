using System;

namespace ForgeVisual;

internal sealed class HoldBook
{
	private readonly bool[] _playing;

	private readonly bool[] _emitting;

	private readonly float[] _until;

	private readonly int[] _key;

	private readonly long[] _started;

	private long _sequence;

	internal int Copies => _playing.Length;

	internal HoldBook(int copies)
	{
		if (copies <= 0)
		{
			throw new ArgumentOutOfRangeException("copies", "An effect keeps at least one copy.");
		}
		_playing = new bool[copies];
		_emitting = new bool[copies];
		_until = new float[copies];
		_key = new int[copies];
		_started = new long[copies];
	}

	internal bool Playing(int copy)
	{
		return _playing[copy];
	}

	internal bool Emitting(int copy)
	{
		return _emitting[copy];
	}

	internal int Find(int key)
	{
		for (int i = 0; i < _playing.Length; i++)
		{
			if (_playing[i] && _emitting[i] && _key[i] == key)
			{
				return i;
			}
		}
		return -1;
	}

	internal int Take(bool[] hold, bool forHold)
	{
		int num = -1;
		int num2 = 0;
		for (int i = 0; i < _playing.Length; i++)
		{
			if (!_playing[i])
			{
				return i;
			}
			if (_started[i] < _started[num2])
			{
				num2 = i;
			}
			if ((!hold[i] || !_emitting[i]) && (num < 0 || _started[i] < _started[num]))
			{
				num = i;
			}
		}
		if (num < 0)
		{
			if (!forHold)
			{
				return num2;
			}
			return -1;
		}
		return num;
	}

	internal void Start(int copy, int key, float now, float window)
	{
		_playing[copy] = true;
		_emitting[copy] = window > 0f;
		_until[copy] = ((window > 0f) ? (now + window) : 0f);
		_started[copy] = ++_sequence;
		_key[copy] = key;
	}

	internal void Extend(int copy, float now, float window)
	{
		_until[copy] = now + window;
	}

	internal bool Expired(int copy, float now)
	{
		if (!_playing[copy] || !_emitting[copy] || now < _until[copy])
		{
			return false;
		}
		_emitting[copy] = false;
		return true;
	}

	internal void Stop(int copy)
	{
		_emitting[copy] = false;
	}

	internal void Finished(int copy)
	{
		_playing[copy] = false;
		_emitting[copy] = false;
	}
}
