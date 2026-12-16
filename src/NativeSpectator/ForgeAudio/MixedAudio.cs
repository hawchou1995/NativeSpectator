using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeAudio;

internal sealed record MixedAudio(float[] Samples, int Channels, int SampleRate)
{
	internal int Frames => Samples.Length / Channels;

	internal double Seconds => (double)Frames / (double)SampleRate;

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Samples = ");
		builder.Append(Samples);
		builder.Append(", Channels = ");
		builder.Append(Channels.ToString());
		builder.Append(", SampleRate = ");
		builder.Append(SampleRate.ToString());
		return true;
	}
}
