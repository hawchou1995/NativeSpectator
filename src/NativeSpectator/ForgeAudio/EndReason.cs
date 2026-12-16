namespace ForgeAudio;

public enum EndReason
{
	Completed,
	Stopped,
	Stolen,
	TargetDestroyed,
	LevelExit,
	CheckpointReload,
	LibraryDisposed,
	DeviceChanged,
	Failed,
	PluginUnloaded,
	Replaced,
	PushedOut
}
