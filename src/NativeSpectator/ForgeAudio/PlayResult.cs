namespace ForgeAudio;

public readonly struct PlayResult
{
	private readonly AudioFailure _error;

	public PlayStatus Status { get; }

	public AudioHandle? Handle { get; }

	public AudioFailure Error
	{
		get
		{
			if (Status != 0 || _error.Code != 0)
			{
				return _error;
			}
			return new AudioFailure(AudioError.NotReady, "Uninitialized play result.");
		}
	}

	public bool Accepted
	{
		get
		{
			PlayStatus status = Status;
			if ((uint)(status - 1) <= 1u)
			{
				return true;
			}
			return false;
		}
	}

	internal PlayResult(PlayStatus status, AudioHandle? handle = null, AudioFailure error = default(AudioFailure))
	{
		Status = status;
		Handle = handle;
		_error = error;
	}
}
