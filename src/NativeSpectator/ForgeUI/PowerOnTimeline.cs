using System;

namespace ForgeUI;

public sealed class PowerOnTimeline
{
	private readonly int[] _groupOf;

	private readonly float[] _starts;

	private readonly PowerOnRhythm _rhythm;

	public int Panels => _groupOf.Length;

	public int Groups => _starts.Length;

	public PowerOnRhythm Rhythm => _rhythm;

	public float LastLit { get; }

	public float Assembled { get; }

	public float DownDark { get; }

	public float DownSeconds { get; }

	public PowerOnTimeline(int[] groupOf, PowerOnRhythm rhythm)
	{
		_groupOf = (int[])(groupOf ?? throw new ArgumentNullException("groupOf")).Clone();
		_rhythm = rhythm ?? throw new ArgumentNullException("rhythm");
		_starts = (float[])rhythm.Starts.Clone();
		if (_starts.Length == 0)
		{
			throw new ArgumentException("the rhythm names no block start", "rhythm");
		}
		int[] groupOf2 = _groupOf;
		for (int i = 0; i < groupOf2.Length; i++)
		{
			int num = groupOf2[i];
			if (num < 0 || num >= _starts.Length)
			{
				throw new ArgumentException("panel block " + num + " has no start", "groupOf");
			}
		}
		float num2 = float.MinValue;
		float[] starts = _starts;
		foreach (float val in starts)
		{
			num2 = Math.Max(num2, val);
		}
		LastLit = num2 + rhythm.ShiftSeconds;
		Assembled = LastLit + rhythm.SeamHold + rhythm.SeamFade;
		DownDark = (float)(Groups - 1) * rhythm.DownStep + rhythm.DownShiftSeconds;
		DownSeconds = rhythm.DownClearStart + rhythm.DownClear;
	}

	public int GroupOf(int panel)
	{
		return _groupOf[panel];
	}

	public float GroupStart(int group)
	{
		return _starts[group];
	}

	public float StartOf(int panel)
	{
		return _starts[_groupOf[panel]];
	}

	public bool IsAssembled(float s)
	{
		return s >= Assembled;
	}

	public float Seed(int panel)
	{
		return (float)_groupOf[panel] * 1.7f + 0.3f;
	}

	public bool Black(int panel, float s)
	{
		return s < StartOf(panel);
	}

	public bool Plain(int panel, float s)
	{
		return s >= StartOf(panel) + _rhythm.ShiftSeconds;
	}

	public float Shift(int panel, float s)
	{
		float num = (s - StartOf(panel)) / Math.Max(0.0001f, _rhythm.ShiftSeconds);
		if (num < 0f || Plain(panel, s))
		{
			return 0f;
		}
		return MathF.Pow(1f - num, 1.6f);
	}

	public float SeamAlpha(float s)
	{
		if (!IsAssembled(s))
		{
			return 1f - Math.Clamp((s - LastLit - _rhythm.SeamHold) / Math.Max(0.0001f, _rhythm.SeamFade), 0f, 1f);
		}
		return 0f;
	}

	public float DownGroup(int group, float d)
	{
		return Math.Clamp((d - (float)(Groups - 1 - group) * _rhythm.DownStep) / Math.Max(0.0001f, _rhythm.DownShiftSeconds), 0f, 1f);
	}

	public float DownShift(int panel, float d)
	{
		return DownGroup(_groupOf[panel], d);
	}

	public float DownBlack(int panel, float d)
	{
		return Math.Clamp((DownShift(panel, d) - 0.6f) / 0.4f, 0f, 1f);
	}

	public float DownAlpha(float d)
	{
		return 1f - Math.Clamp((d - _rhythm.DownClearStart) / Math.Max(0.0001f, _rhythm.DownClear), 0f, 1f);
	}
}
