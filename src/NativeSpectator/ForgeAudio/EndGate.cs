namespace ForgeAudio;

internal sealed class EndGate
{
	internal bool Ended { get; private set; }

	internal bool End()
	{
		if (Ended)
		{
			return false;
		}
		Ended = true;
		return true;
	}
}
