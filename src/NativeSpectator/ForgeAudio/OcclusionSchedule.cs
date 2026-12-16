namespace ForgeAudio;

internal sealed class OcclusionSchedule
{
	internal const int RaysPerFrame = 4;

	internal const double Interval = 0.2;

	private readonly double[] _due = new double[64];

	private int _cursor;

	private int _frame = -1;

	private int _used;

	internal void Reset(int slot)
	{
		_due[slot] = 0.0;
	}

	internal int Next(int frame, double now, bool[] eligible)
	{
		if (frame != _frame)
		{
			_frame = frame;
			_used = 0;
		}
		if (_used == 4)
		{
			return -1;
		}
		for (int i = 0; i < _due.Length; i++)
		{
			int cursor = _cursor;
			_cursor = (_cursor + 1) % _due.Length;
			if (eligible[cursor] && !(now < _due[cursor]))
			{
				_due[cursor] = now + 0.2;
				_used++;
				return cursor;
			}
		}
		return -1;
	}
}
