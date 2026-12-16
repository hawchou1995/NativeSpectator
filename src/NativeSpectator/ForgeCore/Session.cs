namespace ForgeCore;

public static class Session
{
	public static ulong HostLookup => GameEvents.Master;

	public static ulong LocalLookup { get; private set; }

	public static bool IsHost
	{
		get
		{
			if (GameEvents.Master != 0L)
			{
				return GameEvents.Master == LocalLookup;
			}
			return false;
		}
	}

	internal static bool NoteLocal(ulong lookup)
	{
		if (LocalLookup == lookup)
		{
			return false;
		}
		LocalLookup = lookup;
		return true;
	}

	internal static void Reset()
	{
		LocalLookup = 0uL;
	}
}
