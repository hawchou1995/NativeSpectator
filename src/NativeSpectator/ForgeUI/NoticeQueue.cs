using System;

namespace ForgeUI;

public sealed class NoticeQueue
{
	public const float FadeIn = 0.2f;

	public const float FadeOut = 0.4f;

	private readonly string?[] _text;

	private readonly object?[] _owner;

	private readonly NoticeTone[] _tone;

	private readonly float[] _born;

	private readonly float[] _seconds;

	public int Capacity { get; }

	public int Count { get; private set; }

	public int Version { get; private set; }

	public NoticeQueue(int capacity = 4)
	{
		Capacity = Math.Max(1, capacity);
		_text = new string[Capacity];
		_owner = new object[Capacity];
		_tone = new NoticeTone[Capacity];
		_born = new float[Capacity];
		_seconds = new float[Capacity];
	}

	public void Push(string text, NoticeTone tone, float seconds, float now, object? owner = null)
	{
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		for (int i = 0; i < Count; i++)
		{
			if (string.Equals(_text[i], text, StringComparison.Ordinal))
			{
				Remove(i);
				break;
			}
		}
		if (Count == Capacity)
		{
			Count--;
		}
		for (int num = Count; num > 0; num--)
		{
			Copy(num - 1, num);
		}
		_text[0] = text;
		_owner[0] = owner;
		_tone[0] = tone;
		_born[0] = now;
		_seconds[0] = Math.Max(0.1f, seconds);
		Count++;
		Version++;
	}

	public void Tick(float now)
	{
		for (int num = Count - 1; num >= 0; num--)
		{
			if (now - _born[num] >= _seconds[num] + 0.2f + 0.4f)
			{
				Remove(num);
			}
		}
	}

	public void Clear()
	{
		if (Count != 0)
		{
			for (int i = 0; i < Count; i++)
			{
				_text[i] = null;
				_owner[i] = null;
			}
			Count = 0;
			Version++;
		}
	}

	public void Clear(object owner)
	{
		for (int num = Count - 1; num >= 0; num--)
		{
			if (_owner[num] == owner)
			{
				Remove(num);
			}
		}
	}

	public string Text(int index)
	{
		return _text[index];
	}

	public NoticeTone Tone(int index)
	{
		return _tone[index];
	}

	public float Alpha(int index, float now)
	{
		float num = now - _born[index];
		float num2 = _seconds[index] + 0.2f + 0.4f - num;
		return Math.Min(Ease.Clamp01(num / 0.2f), Ease.Clamp01(num2 / 0.4f));
	}

	public float Slide(int index, float now)
	{
		return Ease.OutCubic((now - _born[index]) / 0.2f);
	}

	private void Remove(int index)
	{
		for (int i = index; i < Count - 1; i++)
		{
			Copy(i + 1, i);
		}
		Count--;
		_text[Count] = null;
		_owner[Count] = null;
		Version++;
	}

	private void Copy(int from, int to)
	{
		_text[to] = _text[from];
		_owner[to] = _owner[from];
		_tone[to] = _tone[from];
		_born[to] = _born[from];
		_seconds[to] = _seconds[from];
	}
}
