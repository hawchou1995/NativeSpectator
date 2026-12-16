namespace ForgeUI;

internal sealed class KeyCapture
{
	internal enum Result
	{
		Waiting,
		Bound,
		Cleared,
		Cancelled
	}

	private bool _armed;

	private bool _otherKey;

	private string? _modifier;

	internal bool Active { get; private set; }

	internal KeyChord Chord { get; private set; }

	internal void Begin()
	{
		Active = true;
		_armed = false;
		_otherKey = false;
		_modifier = null;
		Chord = KeyChord.None;
	}

	internal void Stop()
	{
		Active = false;
	}

	internal Result Step(bool anyHeld, string? down, string? modifierDown, string? modifierUp, KeyMods mods)
	{
		if (!Active)
		{
			return Result.Waiting;
		}
		if (!_armed)
		{
			if (!anyHeld)
			{
				_armed = true;
			}
			return Result.Waiting;
		}
		if (down != null)
		{
			_otherKey = true;
			switch (down)
			{
			case "Escape":
				return Finish(Result.Cancelled, KeyChord.None);
			case "Backspace":
			case "Delete":
				if (mods == KeyMods.None)
				{
					return Finish(Result.Cleared, KeyChord.None);
				}
				break;
			}
			return Finish(Result.Bound, new KeyChord(down, mods));
		}
		if (modifierDown != null && _modifier == null)
		{
			_modifier = modifierDown;
			_otherKey = false;
		}
		if (modifierUp != null && modifierUp == _modifier && !_otherKey)
		{
			return Finish(Result.Bound, new KeyChord(modifierUp));
		}
		return Result.Waiting;
	}

	private Result Finish(Result result, KeyChord chord)
	{
		Active = false;
		Chord = chord;
		return result;
	}
}
