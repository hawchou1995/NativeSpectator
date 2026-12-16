using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeAudio;

internal readonly record struct OggInfo(int Channels, int SampleRate, long Frames)
{
	internal long DecodedBytes => Frames * Channels * 4;

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("Channels = ");
		builder.Append(Channels.ToString());
		builder.Append(", SampleRate = ");
		builder.Append(SampleRate.ToString());
		builder.Append(", Frames = ");
		builder.Append(Frames.ToString());
		return true;
	}
}
