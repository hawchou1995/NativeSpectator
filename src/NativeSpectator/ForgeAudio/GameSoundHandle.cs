namespace ForgeAudio;

public sealed class GameSoundHandle
{
	private readonly uint[] _ids;

	private bool _stopped;

	public bool IsPlaying
	{
		get
		{
			if (_stopped)
			{
				return false;
			}
			uint[] ids = _ids;
			for (int i = 0; i < ids.Length; i++)
			{
				if (AkSoundEngine.GetEventIDFromPlayingID(ids[i]) != 0)
				{
					return true;
				}
			}
			return false;
		}
	}

	internal GameSoundHandle(uint[] ids)
	{
		_ids = ids;
	}

	public void Stop()
	{
		if (!_stopped)
		{
			_stopped = true;
			uint[] ids = _ids;
			for (int i = 0; i < ids.Length; i++)
			{
				AkSoundEngine.StopPlayingID(ids[i]);
			}
		}
	}
}
