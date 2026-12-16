namespace ForgeCore;

public sealed class ExpeditionFailedCheck
{
	internal static readonly ExpeditionFailedCheck Shared = new ExpeditionFailedCheck();

	public bool Native { get; internal set; }

	public bool Result { get; set; }
}
