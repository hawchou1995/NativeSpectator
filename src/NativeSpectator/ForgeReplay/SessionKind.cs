namespace ForgeReplay;

internal enum SessionKind : byte
{
	Joined,
	Left,
	CheckpointReached,
	CheckpointReloaded,
	HostChanged
}
