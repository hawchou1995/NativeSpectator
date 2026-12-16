using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeReplay;

internal readonly record struct ShownPoseRecord(bool Stopped, byte Anchor, int Id, int Track, int Name, long StartMs, bool Loop, float Weight, float FadeIn, float FadeOut, ulong Joints, byte[]? Weights, float StopFade)
{
	internal PoseTrackId Key => new PoseTrackId(Anchor, Id, Track);

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("Stopped = ");
		builder.Append(Stopped.ToString());
		builder.Append(", Anchor = ");
		builder.Append(Anchor.ToString());
		builder.Append(", Id = ");
		builder.Append(Id.ToString());
		builder.Append(", Track = ");
		builder.Append(Track.ToString());
		builder.Append(", Name = ");
		builder.Append(Name.ToString());
		builder.Append(", StartMs = ");
		builder.Append(StartMs.ToString());
		builder.Append(", Loop = ");
		builder.Append(Loop.ToString());
		builder.Append(", Weight = ");
		builder.Append(Weight.ToString());
		builder.Append(", FadeIn = ");
		builder.Append(FadeIn.ToString());
		builder.Append(", FadeOut = ");
		builder.Append(FadeOut.ToString());
		builder.Append(", Joints = ");
		builder.Append(Joints.ToString());
		builder.Append(", Weights = ");
		builder.Append(Weights);
		builder.Append(", StopFade = ");
		builder.Append(StopFade.ToString());
		return true;
	}
}
