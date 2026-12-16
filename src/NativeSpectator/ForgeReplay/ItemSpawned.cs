using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeReplay;

internal readonly record struct ItemSpawned(uint TimeMs, uint ItemId, float X, float Y, float Z, uint Mode, ulong Key, bool AtOpen)
{
	internal bool IsGroundPickup => Mode == 2;

	internal const uint PickupMode = 2u;

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("TimeMs = ");
		builder.Append(TimeMs.ToString());
		builder.Append(", ItemId = ");
		builder.Append(ItemId.ToString());
		builder.Append(", X = ");
		builder.Append(X.ToString());
		builder.Append(", Y = ");
		builder.Append(Y.ToString());
		builder.Append(", Z = ");
		builder.Append(Z.ToString());
		builder.Append(", Mode = ");
		builder.Append(Mode.ToString());
		builder.Append(", Key = ");
		builder.Append(Key.ToString());
		builder.Append(", AtOpen = ");
		builder.Append(AtOpen.ToString());
		return true;
	}
}
