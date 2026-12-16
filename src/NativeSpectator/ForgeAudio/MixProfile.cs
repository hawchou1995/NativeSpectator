using System.Runtime.CompilerServices;
using System.Text;

namespace ForgeAudio;

internal readonly record struct MixProfile(float Min, float Max, int Mask)
{
	internal bool Silent => Mask == 0;

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		builder.Append("Min = ");
		builder.Append(Min.ToString());
		builder.Append(", Max = ");
		builder.Append(Max.ToString());
		builder.Append(", Mask = ");
		builder.Append(Mask.ToString());
		return true;
	}
}
