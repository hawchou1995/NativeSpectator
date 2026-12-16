using System;

namespace ForgeUI;

internal sealed class HitFeedbackBook
{
	public struct Kill
	{
		public bool Used;

		public float Born;

		public float X;

		public float Y;

		public float Z;
	}

	public const int Kills = 4;

	public const float HitSeconds = 0.22f;

	public const float KillPulseSeconds = 0.5f;

	public const float KillMarkSeconds = 0.35f;

	public const float ConfirmSeconds = 0.3f;

	public readonly Kill[] Marks = new Kill[4];

	private int _nextKill;

	private int _pulseFrame = int.MinValue;

	public FloatingNumbers Numbers { get; }

	public HitKind PulseKind { get; private set; }

	public float PulseStart { get; private set; } = float.NegativeInfinity;

	public float LastKill { get; private set; } = float.NegativeInfinity;

	public HitFeedbackBook(int numbers)
	{
		Numbers = new FloatingNumbers(numbers);
	}

	public void Pulse(HitKind kind, float now, int frame)
	{
		if (frame != _pulseFrame || (int)kind > (int)PulseKind)
		{
			_pulseFrame = frame;
			PulseKind = kind;
			PulseStart = now;
		}
	}

	public float PulseProgress(float now)
	{
		return (now - PulseStart) / ((PulseKind == HitKind.Kill) ? 0.5f : 0.22f);
	}

	public void Killed(float now, float x, float y, float z)
	{
		Marks[_nextKill] = new Kill
		{
			Used = true,
			Born = now,
			X = x,
			Y = y,
			Z = z
		};
		_nextKill = (_nextKill + 1) % 4;
		LastKill = now;
	}

	public void Tick(float now)
	{
		Numbers.Tick(now);
		for (int i = 0; i < 4; i++)
		{
			if (Marks[i].Used && now - Marks[i].Born > 0.35f)
			{
				Marks[i] = default(Kill);
			}
		}
	}

	public void Clear()
	{
		Numbers.Clear();
		Array.Clear(Marks);
		float lastKill = (PulseStart = float.NegativeInfinity);
		LastKill = lastKill;
		_pulseFrame = int.MinValue;
	}
}
