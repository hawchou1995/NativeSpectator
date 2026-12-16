using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeReplay;

internal readonly record struct PoseTrackId(byte Anchor, int Id, int Track)
{
	internal StateKey State => new StateKey(98, (uint)Id, Track, Anchor);

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("Anchor = ");
		builder.Append(Anchor.ToString());
		builder.Append(", Id = ");
		builder.Append(Id.ToString());
		builder.Append(", Track = ");
		builder.Append(Track.ToString());
		return true;
	}
}
