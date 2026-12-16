namespace ForgeCore;

internal static class WarpGate
{
	public static WarpRefusal Check(WarpMode mode, bool hasAgent, bool isHost, bool isLocalAgent, bool simulatedHere, bool alive, bool stateWarpable, bool sameDimension)
	{
		if (!hasAgent)
		{
			return WarpRefusal.NoAgent;
		}
		if (mode == WarpMode.Local)
		{
			if (isLocalAgent)
			{
				if (sameDimension)
				{
					return WarpRefusal.None;
				}
				return WarpRefusal.Dimension;
			}
			return WarpRefusal.NotLocal;
		}
		if (!isHost && !simulatedHere)
		{
			return WarpRefusal.NotHost;
		}
		if (!alive)
		{
			return WarpRefusal.NotAlive;
		}
		if (!stateWarpable)
		{
			return WarpRefusal.State;
		}
		return WarpRefusal.None;
	}
}
