namespace ForgeAudio;

internal static class ListenerPolicy
{
	internal static ListenerDecision Decide(bool cameraActive, bool ownedOnCamera, int otherActive)
	{
		if (otherActive <= 0)
		{
			if (cameraActive)
			{
				if (!ownedOnCamera)
				{
					return ListenerDecision.CreateOwned;
				}
				return ListenerDecision.KeepOwned;
			}
			return ListenerDecision.Unavailable;
		}
		return ListenerDecision.ReuseExternal;
	}
}
