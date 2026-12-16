namespace ForgeUI;

internal struct KeyGesture
{
	private enum Phase : byte
	{
		Idle,
		Deciding,
		Active,
		Given,
		First,
		Pending,
		Swallow
	}

	internal bool Held;

	internal bool Pressed;

	internal bool Released;

	internal bool On;

	internal bool GiveDown;

	internal bool GiveUp;

	private Phase _phase;

	private float _downAt;

	private bool _giveUpNext;

	private bool _hasFirst;

	internal bool Busy
	{
		get
		{
			Phase phase = _phase;
			bool flag = ((phase == Phase.Idle || phase == Phase.First) ? true : false);
			return !flag;
		}
	}

	internal void Step(bool down, KeyMode mode, float now, float seconds, float tapWait = 0f)
	{
		bool num = Held && Released;
		Pressed = (Released = (GiveDown = (GiveUp = false)));
		if (_giveUpNext)
		{
			_giveUpNext = false;
			GiveUp = true;
		}
		if (num)
		{
			Held = false;
		}
		switch (_phase)
		{
		case Phase.Idle:
			if (!down)
			{
				break;
			}
			switch (mode)
			{
			case KeyMode.Press:
				Start();
				_phase = Phase.Active;
				break;
			case KeyMode.Release:
				_phase = Phase.Deciding;
				break;
			case KeyMode.Double:
				if (_hasFirst && now - _downAt <= seconds)
				{
					_hasFirst = false;
					Start();
					_phase = Phase.Active;
				}
				else
				{
					_hasFirst = true;
					_downAt = now;
					_phase = Phase.First;
				}
				break;
			default:
				_phase = Phase.Deciding;
				_downAt = now;
				break;
			}
			break;
		case Phase.Deciding:
		{
			if (mode == KeyMode.Release)
			{
				if (!down)
				{
					Instant();
					_phase = Phase.Idle;
				}
				break;
			}
			bool flag = now - _downAt >= seconds;
			if (!down)
			{
				if (mode == KeyMode.Tap && !flag && tapWait > 0f)
				{
					_phase = Phase.Pending;
				}
				else if (mode == KeyMode.Tap && !flag)
				{
					Instant();
				}
				else
				{
					GiveDown = true;
					_giveUpNext = true;
				}
				if (_phase != Phase.Pending)
				{
					_phase = Phase.Idle;
				}
			}
			else if (flag)
			{
				if (mode == KeyMode.Hold)
				{
					Start();
					_phase = Phase.Active;
				}
				else
				{
					GiveDown = true;
					_phase = Phase.Given;
				}
			}
			break;
		}
		case Phase.Active:
			if (!down)
			{
				Held = false;
				Released = true;
				_phase = Phase.Idle;
			}
			break;
		case Phase.Given:
			if (!down)
			{
				GiveUp = true;
				_phase = Phase.Idle;
			}
			break;
		case Phase.First:
			if (!down)
			{
				_phase = Phase.Idle;
			}
			break;
		case Phase.Pending:
			if (now - _downAt > tapWait)
			{
				Instant();
				if (down)
				{
					_phase = Phase.Deciding;
					_downAt = now;
				}
				else
				{
					_phase = Phase.Idle;
				}
			}
			else if (down)
			{
				_phase = Phase.Swallow;
			}
			break;
		case Phase.Swallow:
			if (!down)
			{
				_phase = Phase.Idle;
			}
			break;
		}
	}

	private void Start()
	{
		Pressed = (Held = true);
		On = !On;
	}

	private void Instant()
	{
		Start();
		Released = true;
	}

	internal void Drop()
	{
		_giveUpNext = _phase == Phase.Given || _giveUpNext;
		_hasFirst = false;
		Held = (Pressed = (Released = (GiveDown = (GiveUp = false))));
		_phase = Phase.Idle;
	}
}
