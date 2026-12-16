namespace ForgeAudio;

public enum AudioError
{
	None,
	InvalidSettings,
	InvalidSource,
	PathOutsideRoot,
	UnsupportedCodec,
	DecodeFailed,
	AssetLimit,
	InvalidIdentity,
	DuplicateLibrary,
	NotReady,
	LibraryDisposed,
	CueNotFound,
	WrongThread,
	InvalidOptions,
	ListenerUnavailable,
	TargetDestroyed,
	VoiceLimit,
	EnvironmentUnavailable,
	CallbackFailed,
	DeviceChanged,
	Cancelled,
	VoiceFailed
}
