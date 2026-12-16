namespace ForgeAudio;

internal enum ListenerDecision
{
	Unavailable,
	ReuseExternal,
	KeepOwned,
	CreateOwned
}
