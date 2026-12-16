namespace ForgeCore;

internal static class LocalPlayerDownHooks
{
	private static bool _on;

	internal static void Ensure()
	{
		if (!_on)
		{
			_on = true;
			GameHooks.LocalPlayerDied.After(delegate
			{
				GameEvents.NoteLocalPlayerDown();
			});
		}
	}
}
