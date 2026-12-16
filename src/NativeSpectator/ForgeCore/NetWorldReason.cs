namespace ForgeCore;

public enum NetWorldReason : byte
{
	None,
	Session,
	Build,
	Cleanup,
	Host,
	Checkpoint
}
